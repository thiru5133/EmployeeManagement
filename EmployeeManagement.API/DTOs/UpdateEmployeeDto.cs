using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.API.DTOs
{
    /// <summary>
    /// DTO for updating an existing employee.
    /// Mirrors CreateEmployeeDto — both core and extended detail fields can be updated.
    /// </summary>
    public record UpdateEmployeeDto
    {
        // ── Core identity ────────────────────────────────────────────────────
        [Required(ErrorMessage = "Name is required")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 50 characters")]
        public string Name { get; init; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address format")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Department is required")]
        [StringLength(30, MinimumLength = 2, ErrorMessage = "Department must be between 2 and 30 characters")]
        public string Department { get; init; } = string.Empty;

        // ── Extended details (EmployeeDetails table) ─────────────────────────
        [Range(1000, 1000000, ErrorMessage = "Salary must be between 1,000 and 1,000,000")]
        public decimal Salary { get; init; }

        [Required(ErrorMessage = "Joining date is required")]
        public DateTime JoiningDate { get; init; }

        [Phone(ErrorMessage = "Invalid phone number format")]
        [StringLength(20, ErrorMessage = "Phone number must not exceed 20 characters")]
        public string? PhoneNumber { get; init; }

        [StringLength(300, ErrorMessage = "Address must not exceed 300 characters")]
        public string? Address { get; init; }

        /// <summary>
        /// Optional optimistic concurrency token (Base64 in JSON).
        /// When provided, stale updates trigger a 409 Conflict response.
        /// </summary>
        public byte[]? RowVersion { get; init; }
    }
}
