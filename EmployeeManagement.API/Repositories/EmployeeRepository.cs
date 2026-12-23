using EmployeeManagement.API.Data;
using EmployeeManagement.API.DTOs;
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
                .AsNoTracking();

            // 1. Filtering
            if (!string.IsNullOrWhiteSpace(parameters.Department))
            {
                var dept = parameters.Department.Trim();
                query = query.Where(e => e.Department.Contains(dept) ||
                                        (e.DepartmentEntity != null && e.DepartmentEntity.Name.Contains(dept)));
            }

            if (!string.IsNullOrWhiteSpace(parameters.SearchTerm))
            {
                var term = parameters.SearchTerm.Trim();
                query = query.Where(e => e.Name.Contains(term) || e.Email.Contains(term));
            }

            // 2. Count total matching records before pagination
            var totalCount = await query.CountAsync(cancellationToken);

            // 3. Sorting
            query = parameters.SortBy?.ToLowerInvariant() switch
            {
                "salary"      => parameters.IsDescending ? query.OrderByDescending(e => e.Details!.Salary) : query.OrderBy(e => e.Details!.Salary),
                "joiningdate" => parameters.IsDescending ? query.OrderByDescending(e => e.Details!.JoiningDate) : query.OrderBy(e => e.Details!.JoiningDate),
                "department"  => parameters.IsDescending ? query.OrderByDescending(e => e.Department) : query.OrderBy(e => e.Department),
                _             => parameters.IsDescending ? query.OrderByDescending(e => e.Name) : query.OrderBy(e => e.Name)
            };

            // 4. Pagination (Skip / Take)
            var items = await query
                .Skip((parameters.Page - 1) * parameters.PageSize)
                .Take(parameters.PageSize)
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
    }
}
