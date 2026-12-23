using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.API.DTOs
{
    public record CreateDepartmentDto
    {
        [Required(ErrorMessage = "Department name is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Department name must be between 2 and 50 characters.")]
        public string Name { get; init; } = string.Empty;

        [StringLength(200, ErrorMessage = "Description cannot exceed 200 characters.")]
        public string Description { get; init; } = string.Empty;
    }

    public record DepartmentResponseDto
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public int EmployeeCount { get; init; }
        public IEnumerable<EmployeeResponseDto> Employees { get; init; } = Enumerable.Empty<EmployeeResponseDto>();
    }
}
