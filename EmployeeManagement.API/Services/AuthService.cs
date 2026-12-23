using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EmployeeManagement.API.Data;
using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Models;
using EmployeeManagement.API.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EmployeeManagement.API.Services
{
    /// <summary>
    /// Authentication Service responsible for user registration,
    /// PBKDF2-SHA256 password hashing with salt, credentials verification, and JWT generation.
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly AppDbContext? _context;
        private readonly JwtOptions _jwtOptions;
        private readonly ILogger<AuthService> _logger;

        // In-memory user cache for test isolation when DB context is omitted
        private static readonly List<User> InMemoryUsers = new();

        // Fallback demo users for quick testing
        private static readonly Dictionary<string, (string Password, string Role)> FallbackUsers = new(StringComparer.OrdinalIgnoreCase)
        {
            { "admin", ("Admin@123", "Admin") },
            { "user",  ("User@123",  "User") }
        };

        public AuthService(IOptions<JwtOptions> jwtOptions, ILogger<AuthService> logger, AppDbContext? context = null)
        {
            _jwtOptions = jwtOptions.Value;
            _logger = logger;
            _context = context;
        }

        // ── REGISTER ─────────────────────────────────────────────────────────────
        public async Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Attempting registration for username: {Username}", request.Username);

            bool exists;
            if (_context != null)
            {
#pragma warning disable CA1304, CA1311, CA1862 // EF Core translates .ToLower() to SQL LOWER(); StringComparison overloads do not translate on all providers
                exists = await _context.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.Username.ToLower() == request.Username.ToLower() ||
                                   u.Email.ToLower() == request.Email.ToLower(),
                              cancellationToken);
#pragma warning restore CA1304, CA1311, CA1862
            }
            else
            {
                lock (InMemoryUsers)
                {
                    exists = InMemoryUsers.Any(u => u.Username.Equals(request.Username, StringComparison.OrdinalIgnoreCase) ||
                                                    u.Email.Equals(request.Email, StringComparison.OrdinalIgnoreCase));
                }
            }

            if (exists)
            {
                throw new ArgumentException($"User '{request.Username}' or email '{request.Email}' is already registered.");
            }

            CreatePasswordHash(request.Password, out var passwordHash, out var passwordSalt);

            var newUser = new User
            {
                Username     = request.Username.Trim(),
                Email        = request.Email.Trim(),
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Role         = string.IsNullOrWhiteSpace(request.Role) ? "User" : request.Role,
                CreatedAt    = DateTime.UtcNow
            };

            if (_context != null)
            {
                _context.Users.Add(newUser);
                await _context.SaveChangesAsync(cancellationToken);
            }
            else
            {
                lock (InMemoryUsers)
                {
                    newUser.Id = InMemoryUsers.Count + 1;
                    InMemoryUsers.Add(newUser);
                }
            }

            _logger.LogInformation("User {Username} registered successfully with role {Role}.", newUser.Username, newUser.Role);

            return new RegisterResponseDto
            {
                Id       = newUser.Id,
                Username = newUser.Username,
                Email    = newUser.Email,
                Role     = newUser.Role,
                Message  = "User registered successfully."
            };
        }

        // ── LOGIN ────────────────────────────────────────────────────────────────
        public async Task<LoginResponseDto?> AuthenticateAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Authentication attempt for user: {Username}", request.Username);

            string role;

            User? matchedUser = null;
            if (_context != null)
            {
#pragma warning disable CA1304, CA1311, CA1862 // EF Core translates .ToLower() to SQL LOWER(); StringComparison overloads do not translate on all providers
                matchedUser = await _context.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Username.ToLower() == request.Username.ToLower(), cancellationToken);
#pragma warning restore CA1304, CA1311, CA1862
            }
            else
            {
                lock (InMemoryUsers)
                {
                    matchedUser = InMemoryUsers.FirstOrDefault(u => u.Username.Equals(request.Username, StringComparison.OrdinalIgnoreCase));
                }
            }

            if (matchedUser != null)
            {
                if (!VerifyPasswordHash(request.Password, matchedUser.PasswordHash, matchedUser.PasswordSalt))
                {
                    _logger.LogWarning("Authentication failed (bad password) for user: {Username}", request.Username);
                    return null;
                }
                role = matchedUser.Role;
            }
            else if (FallbackUsers.TryGetValue(request.Username, out var fallback) && fallback.Password == request.Password)
            {
                role = fallback.Role;
            }
            else
            {
                _logger.LogWarning("User not found or credentials invalid: {Username}", request.Username);
                return null;
            }

            // Generate JWT using strongly-typed, startup-validated JwtOptions
            var tokenHandler = new JwtSecurityTokenHandler();
            var keyBytes = Encoding.UTF8.GetBytes(_jwtOptions.Key);
            var expiration = DateTime.UtcNow.AddMinutes(_jwtOptions.DurationInMinutes);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, request.Username),
                    new Claim(ClaimTypes.Name, request.Username),
                    new Claim(ClaimTypes.Role, role),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                }),
                Expires = expiration,
                Issuer = _jwtOptions.Issuer,
                Audience = _jwtOptions.Audience,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            _logger.LogInformation("Token issued successfully for {Username} with role {Role}", request.Username, role);

            return new LoginResponseDto
            {
                Token      = tokenString,
                Expiration = expiration,
                Username   = request.Username,
                Role       = role
            };
        }

        // ── PASSWORD HASHING HELPERS (PBKDF2-SHA256) ──────────────────────────────
        private const int SaltSize = 16;          // 128-bit random salt
        private const int HashSize = 32;          // 256-bit derived key
        private const int Iterations = 100_000;

        private static void CreatePasswordHash(string password, out string passwordHash, out string passwordSalt)
        {
            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSize);

            passwordSalt = Convert.ToBase64String(salt);
            passwordHash = Convert.ToBase64String(hash);
        }

        private static bool VerifyPasswordHash(string password, string storedHash, string storedSalt)
        {
            var salt = Convert.FromBase64String(storedSalt);
            var expectedHash = Convert.FromBase64String(storedHash);
            var computedHash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(computedHash, expectedHash);
        }
    }
}
