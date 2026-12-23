namespace EmployeeManagement.API.Models
{
    /// <summary>
    /// Entities whose creation and last-modification timestamps are
    /// maintained automatically by AuditAndSoftDeleteInterceptor.
    /// </summary>
    public interface IAuditableEntity
    {
        DateTime CreatedAtUtc { get; set; }
        DateTime? UpdatedAtUtc { get; set; }
    }

    /// <summary>
    /// Entities that are soft-deleted (flagged) instead of physically removed.
    /// Paired with a global EF Core query filter (!IsDeleted).
    /// </summary>
    public interface ISoftDeletable
    {
        bool IsDeleted { get; set; }
        DateTime? DeletedAtUtc { get; set; }
    }
}
