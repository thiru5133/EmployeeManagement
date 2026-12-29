using EmployeeManagement.API.Models;

namespace EmployeeManagement.API.Repositories
{
    public interface IDepartmentRepository
    {
        Task<IEnumerable<Department>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<Department?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<Department?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<Department> AddAsync(Department department, CancellationToken cancellationToken = default);
        Task DeleteAsync(Department department, CancellationToken cancellationToken = default);
    }
}
