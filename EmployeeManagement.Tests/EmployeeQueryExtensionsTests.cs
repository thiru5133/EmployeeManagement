using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Extensions;
using EmployeeManagement.API.Models;

namespace EmployeeManagement.Tests
{
    public class EmployeeQueryExtensionsTests
    {
        private static IQueryable<Employee> SampleEmployees() => new List<Employee>
        {
            new()
            {
                Id = 1,
                Name = "Alice",
                Email = "alice@example.com",
                Department = "IT",
                DepartmentEntity = new Department { Id = 1, Name = "Engineering" },
                Details = new EmployeeDetails { EmployeeId = 1, Salary = 70000, JoiningDate = new DateTime(2023, 1, 10) }
            },
            new()
            {
                Id = 2,
                Name = "Bob",
                Email = "bob@corp.com",
                Department = "HR",
                DepartmentEntity = new Department { Id = 2, Name = "Human Resources" },
                Details = new EmployeeDetails { EmployeeId = 2, Salary = 50000, JoiningDate = new DateTime(2024, 6, 1) }
            },
            new()
            {
                Id = 3,
                Name = "Charlie",
                Email = "charlie@example.com",
                Department = "Finance",
                Details = null // Verify null Details does not throw during sorting
            }
        }.AsQueryable();

        [Theory]
        [InlineData(null, 3)]
        [InlineData("   ", 3)]
        [InlineData("IT", 1)]
        [InlineData("Engineering", 1)] // Matches navigation DepartmentEntity.Name
        [InlineData("HR", 1)]
        public void FilterByDepartment_FiltersExpectedRows(string? department, int expectedCount)
        {
            var result = SampleEmployees().FilterByDepartment(department).ToList();

            Assert.Equal(expectedCount, result.Count);
        }

        [Theory]
        [InlineData(null, 3)]
        [InlineData("", 3)]
        [InlineData("Alice", 1)]
        [InlineData("corp.com", 1)]
        [InlineData("@example.com", 2)]
        public void Search_MatchesNameOrEmail(string? term, int expectedCount)
        {
            var result = SampleEmployees().Search(term).ToList();

            Assert.Equal(expectedCount, result.Count);
        }

        [Theory]
        [InlineData("salary", true, "Alice")]
        [InlineData("salary", false, "Charlie")] // null Details treated as 0
        [InlineData("joiningdate", true, "Bob")]
        [InlineData("email", false, "Alice")]
        [InlineData("department", true, "Alice")] // Department "IT" sorts first descending
        [InlineData("unknown", true, "Charlie")]   // Falls back to Name
        public void ApplySort_OrdersExpectedFirstRow(string sortBy, bool isDescending, string expectedFirstName)
        {
            var first = SampleEmployees().ApplySort(sortBy, isDescending).First();

            Assert.Equal(expectedFirstName, first.Name);
        }

        [Fact]
        public void Paginate_ReturnsRequestedPageAndClampsInvalidValues()
        {
            var page2 = SampleEmployees().ApplySort("name", false).Paginate(page: 2, pageSize: 1).ToList();
            Assert.Single(page2);
            Assert.Equal("Bob", page2[0].Name);

            var clamped = SampleEmployees().ApplySort("name", false).Paginate(page: 0, pageSize: 0).ToList();
            Assert.Single(clamped);
            Assert.Equal("Alice", clamped[0].Name);
        }

        [Fact]
        public void EmployeeResponseDto_RecordSupportsValueEqualityAndWithExpression()
        {
            var original = new EmployeeResponseDto { Id = 1, Name = "Thiru", Salary = 50000 };
            var copy = new EmployeeResponseDto { Id = 1, Name = "Thiru", Salary = 50000 };
            var updated = original with { Salary = 60000 };

            Assert.Equal(original, copy);
            Assert.NotEqual(original, updated);
            Assert.Equal(50000, original.Salary);
            Assert.Equal(60000, updated.Salary);
        }
    }
}
