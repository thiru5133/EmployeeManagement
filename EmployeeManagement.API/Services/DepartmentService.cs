using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Models;
using EmployeeManagement.API.Repositories;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeManagement.API.Services
{
    public class DepartmentService : IDepartmentService
    {
        public const string AllDepartmentsCacheKey = "departments:all";

        private static readonly MemoryCacheEntryOptions CacheOptions = new()
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
            SlidingExpiration = TimeSpan.FromMinutes(2)
        };

        private readonly IDepartmentRepository _repository;
        private readonly IMemoryCache _cache;
        private readonly ILogger<DepartmentService> _logger;

        public DepartmentService(
            IDepartmentRepository repository,
            IMemoryCache cache,
            ILogger<DepartmentService> logger)
        {
            _repository = repository;
            _cache = cache;
            _logger = logger;
        }

        public async Task<IEnumerable<DepartmentResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            if (_cache.TryGetValue(AllDepartmentsCacheKey, out IReadOnlyList<DepartmentResponseDto>? cached) && cached is not null)
            {
                _logger.LogInformation("Returning {Count} departments from memory cache.", cached.Count);
                return cached;
            }

            _logger.LogInformation("Cache miss — fetching departments with eager-loaded employees.");

            var departments = await _repository.GetAllAsync(cancellationToken);
            var mapped = departments.Select(MapToDto).ToList();

            _cache.Set(AllDepartmentsCacheKey, (IReadOnlyList<DepartmentResponseDto>)mapped, CacheOptions);
            return mapped;
        }

        public async Task<DepartmentResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Fetching department with ID {Id}.", id);

            var department = await _repository.GetByIdAsync(id, cancellationToken);
            if (department is null)
            {
                _logger.LogWarning("Department with ID {Id} was NOT found.", id);
                return null;
            }

            return MapToDto(department);
        }

        public async Task<DepartmentResponseDto> CreateAsync(CreateDepartmentDto dto, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Creating department: {Name}.", dto.Name);

            var department = new Department
            {
                Name        = dto.Name,
                Description = dto.Description
            };

            var created = await _repository.AddAsync(department, cancellationToken);
            _cache.Remove(AllDepartmentsCacheKey);

            return MapToDto(created);
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Deleting department with ID {Id}.", id);

            var department = await _repository.GetTrackedByIdAsync(id, cancellationToken);
            if (department is null)
            {
                _logger.LogWarning("Delete failed — department {Id} not found.", id);
                return false;
            }

            // Employee.DepartmentId uses DeleteBehavior.SetNull, so employees stay intact.
            await _repository.DeleteAsync(department, cancellationToken);
            _cache.Remove(AllDepartmentsCacheKey);

            _logger.LogInformation("Department {Id} deleted successfully.", id);
            return true;
        }

        private static DepartmentResponseDto MapToDto(Department d) => new()
        {
            Id            = d.Id,
            Name          = d.Name,
            Description   = d.Description,
            EmployeeCount = d.Employees.Count,
            Employees     = d.Employees.Select(e => new EmployeeResponseDto
            {
                Id          = e.Id,
                Name        = e.Name,
                Email       = e.Email,
                Department  = e.Department,
                Salary      = e.Details?.Salary ?? 0,
                JoiningDate = e.Details?.JoiningDate ?? default,
                PhoneNumber = e.Details?.PhoneNumber,
                Address     = e.Details?.Address
            })
        };
    }
}
