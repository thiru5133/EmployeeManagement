
namespace EmployeeManagement.API.DTOs
{
    /// <summary>
    /// Read model returned from all employee endpoints.
    /// Flattens both Employee and EmployeeDetails into a single response.
    /// </summary>
    public class EmployeeResponseDto
    {
        // ── Core identity ─────────────────────────────────────────────────────
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;

        // ── Extended details ──────────────────────────────────────────────────
        public decimal Salary { get; set; }
        public DateTime JoiningDate { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
    }
}
