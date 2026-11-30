using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Models;
using EmployeeManagement.API.Repositories;

namespace EmployeeManagement.API.Services
{
    /// <summary>
    /// Concrete implementation of IEmployeeService.
    ///
    /// Day 10 — Table split update:
    ///   CreateAsync / UpdateAsync now also persist an EmployeeDetails row.
    ///   The mapper (MapToDto) flattens both rows into one DTO so the API
    ///   surface is unchanged for callers.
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
        public async Task<IEnumerable<EmployeeResponseDto>> GetAllAsync()
        {
            _logger.LogInformation("Fetching all employees.");

            var employees = await _repository.GetAllAsync();
            var list = employees.ToList();

            _logger.LogInformation("Fetched {Count} employee(s).", list.Count);

            return list.Select(MapToDto);
        }

        // ── GET PAGED ────────────────────────────────────────────────────────────
        public async Task<PagedResult<EmployeeResponseDto>> GetPagedAsync(EmployeeQueryParameters parameters)
        {
            _logger.LogInformation("Fetching paged employees. Page={Page}, Size={Size}, Dept={Dept}, Term={Term}",
                parameters.Page, parameters.PageSize, parameters.Department, parameters.SearchTerm);

            var pagedEntities = await _repository.GetPagedAsync(parameters);

            return new PagedResult<EmployeeResponseDto>
            {
                Data       = pagedEntities.Data.Select(MapToDto),
                Page       = pagedEntities.Page,
                PageSize   = pagedEntities.PageSize,
                TotalCount = pagedEntities.TotalCount
            };
        }

        // ── GET BY ID ───────────────────────────────────────────────────────────
        public async Task<EmployeeResponseDto?> GetByIdAsync(int id)
        {
            _logger.LogInformation("Fetching employee with ID {Id}.", id);

            var employee = await _repository.GetByIdAsync(id);

            if (employee is null)
            {
                _logger.LogWarning("Employee with ID {Id} was NOT found.", id);
                return null;
            }

            _logger.LogInformation("Employee {Id} found: {Name}.", id, employee.Name);
            return MapToDto(employee);
        }

        // ── CREATE ──────────────────────────────────────────────────────────────
        public async Task<EmployeeResponseDto> CreateAsync(CreateEmployeeDto dto)
        {
            _logger.LogInformation("Creating employee: {Name} ({Email}).", dto.Name, dto.Email);

            var employee = new Employee
            {
                Name       = dto.Name,
                Email      = dto.Email,
                Department = dto.Department,
                // Seed the 1-to-1 Details row inline; EF will insert both rows
                // in the same SaveChanges call and wire the FK automatically.
                Details = new EmployeeDetails
                {
                    Salary      = dto.Salary,
                    JoiningDate = dto.JoiningDate,
                    PhoneNumber = dto.PhoneNumber,
                    Address     = dto.Address
                }
            };

            var created = await _repository.AddAsync(employee);

            _logger.LogInformation("Employee created with ID {Id}.", created.Id);
            return MapToDto(created);
        }

        // ── UPDATE ──────────────────────────────────────────────────────────────
        public async Task<bool> UpdateAsync(int id, UpdateEmployeeDto dto)
        {
            _logger.LogInformation("Updating employee with ID {Id}.", id);

            // GetTrackedByIdAsync now Includes Details, so both rows are tracked.
            var employee = await _repository.GetTrackedByIdAsync(id);

            if (employee is null)
            {
                _logger.LogWarning("Update failed — employee {Id} not found.", id);
                return false;
            }

            // Update core fields
            employee.Name       = dto.Name;
            employee.Email      = dto.Email;
            employee.Department = dto.Department;

            // Update extended details — create the row if it doesn't exist yet
            if (employee.Details is null)
            {
                employee.Details = new EmployeeDetails { EmployeeId = id };
            }

            employee.Details.Salary      = dto.Salary;
            employee.Details.JoiningDate = dto.JoiningDate;
            employee.Details.PhoneNumber = dto.PhoneNumber;
            employee.Details.Address     = dto.Address;

            await _repository.UpdateAsync(employee);

            _logger.LogInformation("Employee {Id} updated successfully.", id);
            return true;
        }

        // ── DELETE ──────────────────────────────────────────────────────────────
        public async Task<bool> DeleteAsync(int id)
        {
            _logger.LogInformation("Deleting employee with ID {Id}.", id);

            var employee = await _repository.GetTrackedByIdAsync(id);

            if (employee is null)
            {
                _logger.LogWarning("Delete failed — employee {Id} not found.", id);
                return false;
            }

            // Cascade delete configured in DbContext removes EmployeeDetails too.
            await _repository.DeleteAsync(employee);

            _logger.LogInformation("Employee {Id} deleted successfully.", id);
            return true;
        }

        // ── MAPPER ──────────────────────────────────────────────────────────────
        /// <summary>
        /// Flattens Employee + EmployeeDetails into a single response DTO.
        /// Details may be null for legacy rows that pre-date the table split.
        /// </summary>
        private static EmployeeResponseDto MapToDto(Employee e) => new()
        {
            Id          = e.Id,
            Name        = e.Name,
            Email       = e.Email,
            Department  = e.Department,
            Salary      = e.Details?.Salary ?? 0,
            JoiningDate = e.Details?.JoiningDate ?? default,
            PhoneNumber = e.Details?.PhoneNumber,
            Address     = e.Details?.Address
        };
    }
}
