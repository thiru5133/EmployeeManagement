using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.API.Options
{
    /// <summary>
    /// Strongly-typed JWT configuration bound from the "Jwt" section
    /// and validated at startup via ValidateDataAnnotations().ValidateOnStart().
    /// </summary>
    public class JwtOptions
    {
        public const string SectionName = "Jwt";

        [Required(ErrorMessage = "Jwt:Key is required.")]
        [MinLength(32, ErrorMessage = "Jwt:Key must be at least 32 characters for HS256 signing.")]
        public string Key { get; init; } = string.Empty;

        [Required(ErrorMessage = "Jwt:Issuer is required.")]
        public string Issuer { get; init; } = string.Empty;

        [Required(ErrorMessage = "Jwt:Audience is required.")]
        public string Audience { get; init; } = string.Empty;

        [Range(1, 1440, ErrorMessage = "Jwt:DurationInMinutes must be between 1 and 1440.")]
        public int DurationInMinutes { get; init; } = 60;
    }
}
