using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.API.DTOs
{
    /// <summary>
    /// DTO for creating a new employee.
    /// Includes both core identity fields and extended details
    /// (which are persisted to the EmployeeDetails table).
    /// </summary>
    public class CreateEmployeeDto
    {
        // ── Core identity ────────────────────────────────────────────────────
        [Required(ErrorMessage = "Name is required")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 50 characters")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address format")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Department is required")]
        [StringLength(30, MinimumLength = 2, ErrorMessage = "Department must be between 2 and 30 characters")]
        public string Department { get; set; } = string.Empty;

        // ── Extended details (EmployeeDetails table) ─────────────────────────
        [Range(1000, 1000000, ErrorMessage = "Salary must be between 1,000 and 1,000,000")]
        public decimal Salary { get; set; }

        [Required(ErrorMessage = "Joining date is required")]
        public DateTime JoiningDate { get; set; }

        [Phone(ErrorMessage = "Invalid phone number format")]
        [StringLength(20, ErrorMessage = "Phone number must not exceed 20 characters")]
        public string? PhoneNumber { get; set; }

        [StringLength(300, ErrorMessage = "Address must not exceed 300 characters")]
        public string? Address { get; set; }
    }
}
