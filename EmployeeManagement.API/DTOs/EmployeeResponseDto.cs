namespace EmployeeManagement.API.DTOs
{
    /// <summary>
    /// Immutable read model returned from all employee endpoints.
    /// Flattens both Employee and EmployeeDetails into a single response.
    /// </summary>
    public record EmployeeResponseDto
    {
        // ── Core identity ─────────────────────────────────────────────────────
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string Department { get; init; } = string.Empty;

        // ── Extended details ──────────────────────────────────────────────────
        public decimal Salary { get; init; }
        public DateTime JoiningDate { get; init; }
        public string? PhoneNumber { get; init; }
        public string? Address { get; init; }

        // ── Optimistic concurrency token (Base64 in JSON) ────────────────────
        public byte[]? RowVersion { get; init; }
    }
}
