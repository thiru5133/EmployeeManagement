using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Models;
using EmployeeManagement.API.Repositories;

namespace EmployeeManagement.API.Services
{
    /// <summary>
    /// Concrete implementation of IEmployeeService.
    /// </summary>
    public class EmployeeService : IEmployeeService
    {
        private readonly IEmployeeRepository _repository;
        private readonly ILogger<EmployeeService> _logger;

        public EmployeeService(IEmployeeRepository repository, ILogger<EmployeeService> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        // ── GET ALL ─────────────────────────────────────────────────────────────
        public async Task<IEnumerable<EmployeeResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Fetching all employees.");

            var employees = await _repository.GetAllAsync(cancellationToken);
            var list = employees.ToList();

            _logger.LogInformation("Fetched {Count} employee(s).", list.Count);

            return list.Select(MapToDto);
        }

        // ── GET PAGED ────────────────────────────────────────────────────────────
        public async Task<PagedResult<EmployeeResponseDto>> GetPagedAsync(EmployeeQueryParameters parameters, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Fetching paged employees. Page={Page}, Size={Size}, Dept={Dept}, Term={Term}",
                parameters.Page, parameters.PageSize, parameters.Department, parameters.SearchTerm);

            var pagedEntities = await _repository.GetPagedAsync(parameters, cancellationToken);

            return new PagedResult<EmployeeResponseDto>
            {
                Data       = pagedEntities.Data.Select(MapToDto),
                Page       = pagedEntities.Page,
                PageSize   = pagedEntities.PageSize,
                TotalCount = pagedEntities.TotalCount
            };
        }

        // ── GET BY ID ───────────────────────────────────────────────────────────
        public async Task<EmployeeResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Fetching employee with ID {Id}.", id);

            var employee = await _repository.GetByIdAsync(id, cancellationToken);

            if (employee is null)
            {
                _logger.LogWarning("Employee with ID {Id} was NOT found.", id);
                return null;
            }

            _logger.LogInformation("Employee {Id} found: {Name}.", id, employee.Name);
            return MapToDto(employee);
        }

        // ── CREATE ──────────────────────────────────────────────────────────────
        public async Task<EmployeeResponseDto> CreateAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Creating employee: {Name} ({Email}).", dto.Name, dto.Email);

            var employee = new Employee
            {
                Name       = dto.Name,
                Email      = dto.Email,
                Department = dto.Department,
                Details = new EmployeeDetails
                {
                    Salary      = dto.Salary,
                    JoiningDate = dto.JoiningDate,
                    PhoneNumber = dto.PhoneNumber,
                    Address     = dto.Address
                }
            };

            var created = await _repository.AddAsync(employee, cancellationToken);

            _logger.LogInformation("Employee created with ID {Id}.", created.Id);
            return MapToDto(created);
        }

        // ── UPDATE ──────────────────────────────────────────────────────────────
        public async Task<bool> UpdateAsync(int id, UpdateEmployeeDto dto, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Updating employee with ID {Id}.", id);

            var employee = await _repository.GetTrackedByIdAsync(id, cancellationToken);

            if (employee is null)
            {
                _logger.LogWarning("Update failed — employee {Id} not found.", id);
                return false;
            }

            employee.Name       = dto.Name;
            employee.Email      = dto.Email;
            employee.Department = dto.Department;

            if (employee.Details is null)
            {
                employee.Details = new EmployeeDetails { EmployeeId = id };
            }

            employee.Details.Salary      = dto.Salary;
            employee.Details.JoiningDate = dto.JoiningDate;
            employee.Details.PhoneNumber = dto.PhoneNumber;
            employee.Details.Address     = dto.Address;

            if (dto.RowVersion is { Length: > 0 })
            {
                _repository.SetOriginalRowVersion(employee, dto.RowVersion);
            }

            await _repository.UpdateAsync(employee, cancellationToken);

            _logger.LogInformation("Employee {Id} updated successfully.", id);
            return true;
        }

        // ── DELETE ──────────────────────────────────────────────────────────────
        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Deleting employee with ID {Id}.", id);

            var employee = await _repository.GetTrackedByIdAsync(id, cancellationToken);

            if (employee is null)
            {
                _logger.LogWarning("Delete failed — employee {Id} not found.", id);
                return false;
            }

            await _repository.DeleteAsync(employee, cancellationToken);

            _logger.LogInformation("Employee {Id} deleted successfully.", id);
            return true;
        }

        // ── MAPPER ──────────────────────────────────────────────────────────────
        private static EmployeeResponseDto MapToDto(Employee e) => new()
        {
            Id          = e.Id,
            Name        = e.Name,
            Email       = e.Email,
            Department  = e.Department,
            Salary      = e.Details?.Salary ?? 0,
            JoiningDate = e.Details?.JoiningDate ?? default,
            PhoneNumber = e.Details?.PhoneNumber,
            Address     = e.Details?.Address,
            RowVersion  = e.RowVersion.Length > 0 ? e.RowVersion : null
        };
    }
}
