using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Models;

namespace EmployeeManagement.API.Repositories
{
    /// <summary>
    /// Repository contract for Employee data access.
    /// </summary>
    public interface IEmployeeRepository
    {
        /// <summary>Returns all employees (read-only, no change tracking).</summary>
        Task<IEnumerable<Employee>> GetAllAsync(CancellationToken cancellationToken = default);

        /// <summary>Returns a paginated, filtered, and sorted list of employees.</summary>
        Task<PagedResult<Employee>> GetPagedAsync(EmployeeQueryParameters parameters, CancellationToken cancellationToken = default);

        /// <summary>Returns a single employee by primary key, or null if not found.</summary>
        Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>Adds a new employee and persists the change.</summary>
        Task<Employee> AddAsync(Employee employee, CancellationToken cancellationToken = default);

        /// <summary>Persists changes made to an already-tracked employee entity.</summary>
        Task UpdateAsync(Employee employee, CancellationToken cancellationToken = default);

        /// <summary>Removes the employee and persists the change.</summary>
        Task DeleteAsync(Employee employee, CancellationToken cancellationToken = default);

        /// <summary>Returns true if an employee with the given ID exists.</summary>
        Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns a single tracked employee entity by ID (for Update/Delete operations).
        /// </summary>
        Task<Employee?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Sets the expected RowVersion original value for optimistic concurrency checks.
        /// </summary>
        void SetOriginalRowVersion(Employee employee, byte[] rowVersion);
    }
}
