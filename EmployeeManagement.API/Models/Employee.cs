using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeManagement.API.Models
{
    /// <summary>
    /// Core employee identity record — kept intentionally lean.
    ///
    /// Day 10 — Table split (vertical partitioning):
    ///   Extended fields live in EmployeeDetails (1-to-1 shared PK).
    ///
    /// Phase 3 — EF Core mastery:
    ///   • IAuditableEntity: CreatedAtUtc / UpdatedAtUtc set automatically via interceptor
    ///   • ISoftDeletable: deletes mark IsDeleted = true instead of removing the row
    ///   • RowVersion: SQL Server optimistic concurrency token ([Timestamp])
    /// </summary>
    public class Employee : IAuditableEntity, ISoftDeletable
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

        // Phase 3 (Task 19) — Audit trail
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }

        // Phase 3 (Task 19) — Soft delete
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAtUtc { get; set; }

        // Phase 3 (Task 18) — Optimistic concurrency token (SQL Server rowversion)
        [Timestamp]
        public byte[] RowVersion { get; set; } = [];
    }
}
