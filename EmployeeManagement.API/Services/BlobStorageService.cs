using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using EmployeeManagement.API.Options;
using Microsoft.Extensions.Options;

namespace EmployeeManagement.API.Services
{
    /// <summary>
    /// Stores and serves employee avatars from a private Azure Blob Storage container.
    /// Blobs are organized as: employees/{employeeId}/avatar.{ext}
    /// </summary>
    public class BlobStorageService : IBlobStorageService
    {
        public const long MaxAvatarSizeBytes = 5 * 1024 * 1024; // 5 MB

        private static readonly Dictionary<string, string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = ".jpg",
            ["image/png"]  = ".png",
            ["image/webp"] = ".webp"
        };

        private readonly BlobServiceClient? _blobServiceClient;
        private readonly BlobStorageOptions _options;
        private readonly ILogger<BlobStorageService> _logger;

        public BlobStorageService(
            IOptions<BlobStorageOptions> options,
            ILogger<BlobStorageService> logger,
            BlobServiceClient? blobServiceClient = null)
        {
            _options = options.Value;
            _logger = logger;
            _blobServiceClient = blobServiceClient;
        }

        public async Task<AvatarUploadResult> UploadEmployeeAvatarAsync(
            int employeeId,
            Stream content,
            string contentType,
            long sizeBytes,
            CancellationToken cancellationToken = default)
        {
            ValidateAvatar(contentType, sizeBytes);

            var container = GetContainerClient();
            var prefix = GetEmployeePrefix(employeeId);
            var extension = AllowedContentTypes[contentType];
            var blobName = $"{prefix}avatar{extension}";

            // Remove any prior avatar with a different extension so each employee keeps one file.
            await foreach (var existing in container.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, cancellationToken))
            {
                if (!existing.Name.Equals(blobName, StringComparison.OrdinalIgnoreCase))
                {
                    await container.DeleteBlobIfExistsAsync(existing.Name, cancellationToken: cancellationToken);
                }
            }

            var blobClient = container.GetBlobClient(blobName);
            await blobClient.UploadAsync(
                content,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
                },
                cancellationToken);

            _logger.LogInformation("Uploaded avatar blob {BlobName} ({SizeBytes} bytes) to {Container}.",
                blobName, sizeBytes, _options.AvatarContainer);

            return new AvatarUploadResult(
                BlobName: blobName,
                Container: _options.AvatarContainer,
                ContentType: contentType,
                SizeBytes: sizeBytes,
                BlobUri: blobClient.Uri.ToString());
        }

        public async Task<AvatarDownloadResult?> DownloadEmployeeAvatarAsync(
            int employeeId,
            CancellationToken cancellationToken = default)
        {
            var container = GetContainerClient();
            var prefix = GetEmployeePrefix(employeeId);

            await foreach (var item in container.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, cancellationToken))
            {
                var blobClient = container.GetBlobClient(item.Name);
                var response = await blobClient.DownloadStreamingAsync(cancellationToken: cancellationToken);
                var contentType = response.Value.Details.ContentType ?? "application/octet-stream";
                var fileName = Path.GetFileName(item.Name);

                return new AvatarDownloadResult(response.Value.Content, contentType, fileName);
            }

            return null;
        }

        public async Task<bool> DeleteEmployeeAvatarAsync(
            int employeeId,
            CancellationToken cancellationToken = default)
        {
            var container = GetContainerClient();
            var prefix = GetEmployeePrefix(employeeId);
            var deletedAny = false;

            await foreach (var item in container.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, cancellationToken))
            {
                var response = await container.DeleteBlobIfExistsAsync(item.Name, cancellationToken: cancellationToken);
                if (response.Value)
                {
                    deletedAny = true;
                }
            }

            if (deletedAny)
            {
                _logger.LogInformation("Deleted avatar blob(s) for employee {EmployeeId}.", employeeId);
            }

            return deletedAny;
        }

        private static string GetEmployeePrefix(int employeeId) => $"employees/{employeeId}/";

        private static void ValidateAvatar(string contentType, long sizeBytes)
        {
            if (sizeBytes <= 0)
                throw new ArgumentException("Avatar file cannot be empty.");

            if (sizeBytes > MaxAvatarSizeBytes)
                throw new ArgumentException("Avatar file cannot exceed 5 MB.");

            if (!AllowedContentTypes.ContainsKey(contentType))
                throw new ArgumentException("Only JPEG, PNG, and WebP images are supported.");
        }

        private BlobContainerClient GetContainerClient()
        {
            if (_blobServiceClient is null)
            {
                throw new InvalidOperationException(
                    "Azure Blob Storage is not configured. Set Storage:AccountName (for Managed Identity) or Storage:ConnectionString (for Azurite).");
            }

            return _blobServiceClient.GetBlobContainerClient(_options.AvatarContainer);
        }
    }
}
