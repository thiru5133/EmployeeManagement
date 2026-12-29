using EmployeeManagement.API.DTOs;

namespace EmployeeManagement.API.Services
{
    public interface IDepartmentService
    {
        Task<IEnumerable<DepartmentResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<DepartmentResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<DepartmentResponseDto> CreateAsync(CreateDepartmentDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
