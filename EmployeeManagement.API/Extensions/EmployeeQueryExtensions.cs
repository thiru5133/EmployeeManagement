using EmployeeManagement.API.Models;

namespace EmployeeManagement.API.Extensions
{
    /// <summary>
    /// Reusable IQueryable&lt;Employee&gt; extension methods for filtering,
    /// searching, sorting, and pagination with deferred execution.
    /// </summary>
    public static class EmployeeQueryExtensions
    {
        public static IQueryable<Employee> FilterByDepartment(this IQueryable<Employee> query, string? department)
        {
            if (string.IsNullOrWhiteSpace(department))
                return query;

            var dept = department.Trim();
            return query.Where(e =>
                e.Department.Contains(dept) ||
                (e.DepartmentEntity != null && e.DepartmentEntity.Name.Contains(dept)));
        }

        public static IQueryable<Employee> Search(this IQueryable<Employee> query, string? searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return query;

            var term = searchTerm.Trim();
            return query.Where(e => e.Name.Contains(term) || e.Email.Contains(term));
        }

        public static IQueryable<Employee> ApplySort(this IQueryable<Employee> query, string? sortBy, bool isDescending)
        {
            return sortBy?.ToLowerInvariant() switch
            {
                "salary"      => isDescending
                    ? query.OrderByDescending(e => e.Details != null ? e.Details.Salary : 0)
                    : query.OrderBy(e => e.Details != null ? e.Details.Salary : 0),
                "joiningdate" => isDescending
                    ? query.OrderByDescending(e => e.Details != null ? e.Details.JoiningDate : DateTime.MinValue)
                    : query.OrderBy(e => e.Details != null ? e.Details.JoiningDate : DateTime.MinValue),
                "department"  => isDescending
                    ? query.OrderByDescending(e => e.Department)
                    : query.OrderBy(e => e.Department),
                "email"       => isDescending
                    ? query.OrderByDescending(e => e.Email)
                    : query.OrderBy(e => e.Email),
                _             => isDescending
                    ? query.OrderByDescending(e => e.Name)
                    : query.OrderBy(e => e.Name)
            };
        }

        public static IQueryable<Employee> Paginate(this IQueryable<Employee> query, int page, int pageSize)
        {
            var safePage = page < 1 ? 1 : page;
            var safePageSize = pageSize < 1 ? 1 : pageSize;

            return query
                .Skip((safePage - 1) * safePageSize)
                .Take(safePageSize);
        }
    }
}
