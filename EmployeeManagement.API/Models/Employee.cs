using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeManagement.API.Models
{
    /// <summary>
    /// Core employee identity record — kept intentionally lean.
    ///
    /// Day 10 — Table split (vertical partitioning):
    ///   Salary, JoiningDate, and other extended fields have been moved to
    ///   EmployeeDetails, which shares the same primary key (1-to-1).
    ///
    ///   Keeping core identity columns here means:
    ///     ✅ Smaller row size → more rows fit per data page → faster scans
    ///     ✅ Hot columns (Name, Email) stay separate from cold columns (Address)
    ///     ✅ The extended table can grow without touching this schema
    /// </summary>
    public class Employee
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        // Legacy string column kept for backward compatibility — the canonical
        // department is DepartmentEntity (FK below).
        [Required]
        [MaxLength(50)]
        public string Department { get; set; } = string.Empty;

        // Day 9 — Relationship: 1 Department to Many Employees
        public int? DepartmentId { get; set; }

        [ForeignKey(nameof(DepartmentId))]
        public Department? DepartmentEntity { get; set; }

        // Day 10 — 1-to-1 navigation to extended details
        public EmployeeDetails? Details { get; set; }
    }
}
