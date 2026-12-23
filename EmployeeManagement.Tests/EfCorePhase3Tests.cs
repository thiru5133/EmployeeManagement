using System.Text.Json;
using EmployeeManagement.API.Data;
using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Middleware;
using EmployeeManagement.API.Models;
using EmployeeManagement.API.Repositories;
using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace EmployeeManagement.Tests
{
    public class EfCorePhase3Tests
    {
        private static AppDbContext CreateModelContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer("Server=localhost;Database=ModelOnlyTest;Trusted_Connection=True;")
                .Options;

            return new AppDbContext(options);
        }

        [Fact]
        public void AppDbContext_ConfiguresUniqueIndexesAndFilteredEmployeeEmailIndex()
        {
            using var context = CreateModelContext();

            var employeeEntity = context.Model.FindEntityType(typeof(Employee))!;
            var emailIndex = employeeEntity.GetIndexes()
                .Single(i => i.Properties.Any(p => p.Name == nameof(Employee.Email)));

            Assert.True(emailIndex.IsUnique);
            Assert.Equal("[IsDeleted] = 0", emailIndex.GetFilter());

            var userEntity = context.Model.FindEntityType(typeof(User))!;
            Assert.True(userEntity.GetIndexes()
                .Single(i => i.Properties.Any(p => p.Name == nameof(User.Username)))
                .IsUnique);
            Assert.True(userEntity.GetIndexes()
                .Single(i => i.Properties.Any(p => p.Name == nameof(User.Email)))
                .IsUnique);
        }

        [Fact]
        public void AppDbContext_ConfiguresSoftDeleteQueryFiltersAndRowVersion()
        {
            using var context = CreateModelContext();

            var employeeEntity = context.Model.FindEntityType(typeof(Employee))!;
            var detailsEntity = context.Model.FindEntityType(typeof(EmployeeDetails))!;

            Assert.NotEmpty(employeeEntity.GetDeclaredQueryFilters());
            Assert.NotEmpty(detailsEntity.GetDeclaredQueryFilters());

            var rowVersion = employeeEntity.FindProperty(nameof(Employee.RowVersion))!;
            Assert.True(rowVersion.IsConcurrencyToken);
        }

        [Fact]
        public async Task GlobalExceptionMiddleware_MapsDbUpdateConcurrencyException_To409Conflict()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Path = "/api/employee/1";
            httpContext.Response.Body = new MemoryStream();

            var middleware = new GlobalExceptionMiddleware(
                _ => throw new DbUpdateConcurrencyException("Row modified by another user."),
                NullLogger<GlobalExceptionMiddleware>.Instance);

            // Act
            await middleware.InvokeAsync(httpContext);

            // Assert
            Assert.Equal(StatusCodes.Status409Conflict, httpContext.Response.StatusCode);
            Assert.Equal("application/problem+json", httpContext.Response.ContentType);

            httpContext.Response.Body.Position = 0;
            using var doc = await JsonDocument.ParseAsync(httpContext.Response.Body);
            Assert.Equal(409, doc.RootElement.GetProperty("status").GetInt32());
            Assert.Equal("Concurrency Conflict", doc.RootElement.GetProperty("title").GetString());
        }

        [Fact]
        public async Task EmployeeService_UpdateAsync_SetsOriginalRowVersionWhenProvided()
        {
            // Arrange
            var rowVersion = new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 };
            var entity = new Employee
            {
                Id = 1,
                Name = "Thiru",
                Email = "thiru@example.com",
                Department = "IT",
                Details = new EmployeeDetails { EmployeeId = 1, Salary = 50000, JoiningDate = new DateTime(2024, 1, 1) }
            };

            var repo = Substitute.For<IEmployeeRepository>();
            repo.GetTrackedByIdAsync(1, Arg.Any<CancellationToken>()).Returns(entity);
            var service = new EmployeeService(repo, NullLogger<EmployeeService>.Instance);

            var dto = new UpdateEmployeeDto
            {
                Name = "Thiru Updated",
                Email = "thiru@example.com",
                Department = "IT",
                Salary = 55000,
                JoiningDate = new DateTime(2024, 1, 1),
                RowVersion = rowVersion
            };

            // Act
            var updated = await service.UpdateAsync(1, dto);

            // Assert
            Assert.True(updated);
            repo.Received(1).SetOriginalRowVersion(entity, rowVersion);
            await repo.Received(1).UpdateAsync(entity, Arg.Any<CancellationToken>());
        }
    }
}
