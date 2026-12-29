namespace EmployeeManagement.API.Services
{
    public record AvatarUploadResult(
        string BlobName,
        string Container,
        string ContentType,
        long SizeBytes,
        string BlobUri);

    public record AvatarDownloadResult(
        Stream Content,
        string ContentType,
        string FileName);

    public interface IBlobStorageService
    {
        Task<AvatarUploadResult> UploadEmployeeAvatarAsync(
            int employeeId,
            Stream content,
            string contentType,
            long sizeBytes,
            CancellationToken cancellationToken = default);

        Task<AvatarDownloadResult?> DownloadEmployeeAvatarAsync(
            int employeeId,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteEmployeeAvatarAsync(
            int employeeId,
            CancellationToken cancellationToken = default);
    }
}
