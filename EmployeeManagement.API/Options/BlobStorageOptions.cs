namespace EmployeeManagement.API.Options
{
    /// <summary>
    /// Configuration for Azure Blob Storage bound from the "Storage" section.
    /// In Azure Container Apps, AccountName + AvatarContainer are injected by Bicep
    /// and authenticated passwordlessly via User-Assigned Managed Identity (DefaultAzureCredential).
    /// </summary>
    public class BlobStorageOptions
    {
        public const string SectionName = "Storage";

        public string AccountName { get; init; } = string.Empty;

        public string AvatarContainer { get; init; } = "employee-avatars";

        /// <summary>
        /// Optional connection string for local Azurite testing.
        /// Leave empty in Azure so DefaultAzureCredential (Managed Identity) is used.
        /// </summary>
        public string? ConnectionString { get; init; }
    }
}
