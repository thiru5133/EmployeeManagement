using EmployeeManagement.API.Data;
using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Extensions;
using EmployeeManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.API.Repositories
{
    /// <summary>
    /// EF Core implementation of IEmployeeRepository.
    /// </summary>
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly AppDbContext _context;

        public EmployeeRepository(AppDbContext context)
        {
            _context = context;
        }

        // ── GET ALL ──────────────────────────────────────────────────────────────
        public async Task<IEnumerable<Employee>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Employees
                .Include(e => e.DepartmentEntity) // Eager-load department
                .Include(e => e.Details)           // Eager-load extended details
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        // ── GET PAGED ────────────────────────────────────────────────────────────
        public async Task<PagedResult<Employee>> GetPagedAsync(EmployeeQueryParameters parameters, CancellationToken cancellationToken = default)
        {
            var query = _context.Employees
                .Include(e => e.DepartmentEntity)
                .Include(e => e.Details)
                .AsNoTracking()
                .FilterByDepartment(parameters.Department)
                .Search(parameters.SearchTerm);

            // Count total matching records before pagination
            var totalCount = await query.CountAsync(cancellationToken);

            // Sort and paginate (deferred LINQ pipeline executed in SQL)
            var items = await query
                .ApplySort(parameters.SortBy, parameters.IsDescending)
                .Paginate(parameters.Page, parameters.PageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<Employee>
            {
                Data = items,
                Page = parameters.Page,
                PageSize = parameters.PageSize,
                TotalCount = totalCount
            };
        }

        // ── GET BY ID ────────────────────────────────────────────────────────────
        public async Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Employees
                .Include(e => e.Details)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        }

        // ── ADD ──────────────────────────────────────────────────────────────────
        public async Task<Employee> AddAsync(Employee employee, CancellationToken cancellationToken = default)
        {
            _context.Employees.Add(employee);
            await _context.SaveChangesAsync(cancellationToken);
            return employee;    // EF populates the generated Id after SaveChanges
        }

        // ── UPDATE ───────────────────────────────────────────────────────────────
        public async Task UpdateAsync(Employee employee, CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        // ── DELETE ───────────────────────────────────────────────────────────────
        public async Task DeleteAsync(Employee employee, CancellationToken cancellationToken = default)
        {
            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync(cancellationToken);
        }

        // ── EXISTS ───────────────────────────────────────────────────────────────
        public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Employees.AnyAsync(e => e.Id == id, cancellationToken);
        }

        // ── GET TRACKED ──────────────────────────────────────────────────────────
        public async Task<Employee?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Employees
                .Include(e => e.Details)
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        }

        // ── CONCURRENCY ──────────────────────────────────────────────────────────
        public void SetOriginalRowVersion(Employee employee, byte[] rowVersion)
        {
            _context.Entry(employee).Property(e => e.RowVersion).OriginalValue = rowVersion;
        }
    }
}
