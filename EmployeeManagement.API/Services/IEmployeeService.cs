using EmployeeManagement.API.DTOs;

namespace EmployeeManagement.API.Services
{
    /// <summary>
    /// Contract for all Employee business operations.
    /// </summary>
    public interface IEmployeeService
    {
        Task<IEnumerable<EmployeeResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<PagedResult<EmployeeResponseDto>> GetPagedAsync(EmployeeQueryParameters parameters, CancellationToken cancellationToken = default);
        Task<EmployeeResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<EmployeeResponseDto> CreateAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(int id, UpdateEmployeeDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
