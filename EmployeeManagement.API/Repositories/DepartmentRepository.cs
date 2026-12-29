using EmployeeManagement.API.Data;
using EmployeeManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.API.Repositories
{
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly AppDbContext _context;

        public DepartmentRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Department>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Departments
                .Include(d => d.Employees)
                    .ThenInclude(e => e.Details)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<Department?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Departments
                .Include(d => d.Employees)
                    .ThenInclude(e => e.Details)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        }

        public async Task<Department?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Departments
                .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        }

        public async Task<Department> AddAsync(Department department, CancellationToken cancellationToken = default)
        {
            _context.Departments.Add(department);
            await _context.SaveChangesAsync(cancellationToken);
            return department;
        }

        public async Task DeleteAsync(Department department, CancellationToken cancellationToken = default)
        {
            _context.Departments.Remove(department);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
