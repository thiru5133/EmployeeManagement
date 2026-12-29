using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Models;
using EmployeeManagement.API.Repositories;
using EmployeeManagement.API.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace EmployeeManagement.Tests
{
    public class DepartmentServiceTests
    {
        private static DepartmentService CreateService(IDepartmentRepository repository, IMemoryCache cache)
            => new(repository, cache, NullLogger<DepartmentService>.Instance);

        [Fact]
        public async Task GetAllAsync_CachesResultAndSkipsRepositoryOnSecondCall()
        {
            // Arrange
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var repo = Substitute.For<IDepartmentRepository>();
            repo.GetAllAsync(Arg.Any<CancellationToken>()).Returns(new List<Department>
            {
                new() { Id = 1, Name = "Engineering", Description = "Eng" }
            });
            var service = CreateService(repo, cache);

            // Act
            var first = (await service.GetAllAsync()).ToList();
            var second = (await service.GetAllAsync()).ToList();

            // Assert
            Assert.Single(first);
            Assert.Single(second);
            await repo.Received(1).GetAllAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task CreateAsync_InvalidatesDepartmentsCache()
        {
            // Arrange
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var repo = Substitute.For<IDepartmentRepository>();
            repo.GetAllAsync(Arg.Any<CancellationToken>()).Returns(new List<Department>
            {
                new() { Id = 1, Name = "Engineering", Description = "Eng" }
            });
            repo.AddAsync(Arg.Any<Department>(), Arg.Any<CancellationToken>())
                .Returns(callInfo =>
                {
                    var d = callInfo.Arg<Department>();
                    d.Id = 2;
                    return d;
                });

            var service = CreateService(repo, cache);

            // Populate cache, create department, fetch again
            await service.GetAllAsync();
            await service.CreateAsync(new CreateDepartmentDto { Name = "Sales", Description = "Sales team" });
            await service.GetAllAsync();

            // Assert — repository should be queried twice (initial + after cache invalidation)
            await repo.Received(2).GetAllAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task DeleteAsync_WhenFound_DeletesAndInvalidatesCache()
        {
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var dept = new Department { Id = 1, Name = "Engineering", Description = "Eng" };
            var repo = Substitute.For<IDepartmentRepository>();
            repo.GetAllAsync(Arg.Any<CancellationToken>()).Returns(new List<Department> { dept });
            repo.GetTrackedByIdAsync(1, Arg.Any<CancellationToken>()).Returns(dept);

            var service = CreateService(repo, cache);

            await service.GetAllAsync();
            var deleted = await service.DeleteAsync(1);
            await service.GetAllAsync();

            Assert.True(deleted);
            await repo.Received(1).DeleteAsync(dept, Arg.Any<CancellationToken>());
            await repo.Received(2).GetAllAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task DeleteAsync_WhenNotFound_ReturnsFalse()
        {
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var repo = Substitute.For<IDepartmentRepository>();
            repo.GetTrackedByIdAsync(999, Arg.Any<CancellationToken>()).Returns((Department?)null);

            var service = CreateService(repo, cache);

            var deleted = await service.DeleteAsync(999);

            Assert.False(deleted);
            await repo.DidNotReceive().DeleteAsync(Arg.Any<Department>(), Arg.Any<CancellationToken>());
        }
    }
}
