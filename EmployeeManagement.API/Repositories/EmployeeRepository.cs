using EmployeeManagement.API.Data;
using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.API.Repositories
{
    /// <summary>
    /// EF Core implementation of IEmployeeRepository.
    ///
    /// Day 10 — Table split update:
    ///   All queries now Include(e => e.Details) so the extended information
    ///   from EmployeeDetails is loaded alongside the core Employee row.
    /// </summary>
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly AppDbContext _context;

        public EmployeeRepository(AppDbContext context)
        {
            _context = context;
        }

        // ── GET ALL ──────────────────────────────────────────────────────────────
        public async Task<IEnumerable<Employee>> GetAllAsync()
        {
            return await _context.Employees
                .Include(e => e.DepartmentEntity) // Eager-load department
                .Include(e => e.Details)           // Eager-load extended details
                .AsNoTracking()
                .ToListAsync();
        }

        // ── GET PAGED ────────────────────────────────────────────────────────────
        public async Task<PagedResult<Employee>> GetPagedAsync(EmployeeQueryParameters parameters)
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
            var totalCount = await query.CountAsync();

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
                .ToListAsync();

            return new PagedResult<Employee>
            {
                Data = items,
                Page = parameters.Page,
                PageSize = parameters.PageSize,
                TotalCount = totalCount
            };
        }

        // ── GET BY ID ────────────────────────────────────────────────────────────
        public async Task<Employee?> GetByIdAsync(int id)
        {
            return await _context.Employees
                .Include(e => e.Details)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        // ── ADD ──────────────────────────────────────────────────────────────────
        public async Task<Employee> AddAsync(Employee employee)
        {
            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();
            return employee;    // EF populates the generated Id after SaveChanges
        }

        // ── UPDATE ───────────────────────────────────────────────────────────────
        public async Task UpdateAsync(Employee employee)
        {
            // The entity is already tracked by EF Core (fetched via FindAsync in
            // the service); calling SaveChanges persists all property changes.
            await _context.SaveChangesAsync();
        }

        // ── DELETE ───────────────────────────────────────────────────────────────
        public async Task DeleteAsync(Employee employee)
        {
            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();
        }

        // ── EXISTS ───────────────────────────────────────────────────────────────
        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Employees.AnyAsync(e => e.Id == id);
        }

        // ── GET TRACKED ──────────────────────────────────────────────────────────
        public async Task<Employee?> GetTrackedByIdAsync(int id)
        {
            // Include Details so the navigation is tracked — required for update.
            return await _context.Employees
                .Include(e => e.Details)
                .FirstOrDefaultAsync(e => e.Id == id);
        }
    }
}
