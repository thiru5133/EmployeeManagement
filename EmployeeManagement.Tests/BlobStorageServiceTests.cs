using EmployeeManagement.API.Options;
using EmployeeManagement.API.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EmployeeManagement.Tests
{
    public class BlobStorageServiceTests
    {
        private static BlobStorageService CreateServiceWithoutClient() =>
            new(
                Options.Create(new BlobStorageOptions { AvatarContainer = "employee-avatars" }),
                NullLogger<BlobStorageService>.Instance,
                blobServiceClient: null);

        [Theory]
        [InlineData("application/pdf", 100)]
        [InlineData("image/gif", 100)]
        [InlineData("image/png", 0)]
        [InlineData("image/png", BlobStorageService.MaxAvatarSizeBytes + 1)]
        public async Task UploadEmployeeAvatarAsync_WithInvalidFile_ThrowsArgumentException(string contentType, long sizeBytes)
        {
            var service = CreateServiceWithoutClient();
            using var stream = new MemoryStream([1, 2, 3]);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.UploadEmployeeAvatarAsync(1, stream, contentType, sizeBytes));
        }

        [Fact]
        public async Task UploadEmployeeAvatarAsync_WhenClientNotConfigured_ThrowsInvalidOperationException()
        {
            var service = CreateServiceWithoutClient();
            using var stream = new MemoryStream([1, 2, 3]);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UploadEmployeeAvatarAsync(1, stream, "image/png", 3));
        }
    }
}
