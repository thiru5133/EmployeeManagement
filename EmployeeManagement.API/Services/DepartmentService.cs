using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Models;
using EmployeeManagement.API.Repositories;

namespace EmployeeManagement.API.Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly IDepartmentRepository _repository;
        private readonly ILogger<DepartmentService> _logger;

        public DepartmentService(IDepartmentRepository repository, ILogger<DepartmentService> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public async Task<IEnumerable<DepartmentResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Fetching departments with eager-loaded employees.");

            var departments = await _repository.GetAllAsync(cancellationToken);
            return departments.Select(MapToDto);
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
            return MapToDto(created);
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
