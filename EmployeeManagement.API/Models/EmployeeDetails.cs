using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeManagement.API.Models
{
    /// <summary>
    /// Extended employee information stored in a separate table (vertical split).
    ///
    /// Design — 1-to-1 relationship with Employee:
    ///   • EmployeeDetails.EmployeeId is both the Primary Key AND the Foreign Key.
    ///   • This is the EF Core "shared primary key" pattern for 1-to-1 splits.
    ///   • The Employees table stays lean (identity + department lookup).
    ///   • EmployeeDetails holds salary, joining date, and any future extended fields
    ///     (phone, address, emergency contact, bio, etc.) without bloating the core row.
    /// </summary>
    public class EmployeeDetails
    {
        /// <summary>
        /// Primary Key — also the Foreign Key to Employees.Id (shared PK pattern).
        /// </summary>
        [Key]
        public int EmployeeId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Salary { get; set; }

        [Required]
        public DateTime JoiningDate { get; set; }

        [MaxLength(20)]
        public string? PhoneNumber { get; set; }

        [MaxLength(300)]
        public string? Address { get; set; }

        // ── Navigation property (back to core row) ───────────────────────────
        [ForeignKey(nameof(EmployeeId))]
        public Employee Employee { get; set; } = null!;
    }
}
