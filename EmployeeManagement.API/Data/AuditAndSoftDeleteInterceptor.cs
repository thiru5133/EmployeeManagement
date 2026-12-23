using EmployeeManagement.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EmployeeManagement.API.Data
{
    /// <summary>
    /// Automatically populates audit timestamps (CreatedAtUtc / UpdatedAtUtc)
    /// and converts physical deletes on ISoftDeletable entities into soft deletes.
    /// </summary>
    public class AuditAndSoftDeleteInterceptor : SaveChangesInterceptor
    {
        private readonly TimeProvider _timeProvider;

        public AuditAndSoftDeleteInterceptor(TimeProvider? timeProvider = null)
        {
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            ApplyAuditAndSoftDelete(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            ApplyAuditAndSoftDelete(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private void ApplyAuditAndSoftDelete(DbContext? context)
        {
            if (context is null)
                return;

            var utcNow = _timeProvider.GetUtcNow().UtcDateTime;

            foreach (var entry in context.ChangeTracker.Entries())
            {
                if (entry.State == EntityState.Added && entry.Entity is IAuditableEntity addedAuditable)
                {
                    addedAuditable.CreatedAtUtc = utcNow;
                    addedAuditable.UpdatedAtUtc = null;
                }
                else if (entry.State == EntityState.Modified && entry.Entity is IAuditableEntity modifiedAuditable)
                {
                    modifiedAuditable.UpdatedAtUtc = utcNow;
                }
                else if (entry.State == EntityState.Deleted && entry.Entity is ISoftDeletable softDeletable)
                {
                    // Convert physical DELETE into UPDATE setting IsDeleted = true
                    entry.State = EntityState.Modified;
                    softDeletable.IsDeleted = true;
                    softDeletable.DeletedAtUtc = utcNow;

                    if (entry.Entity is IAuditableEntity deletedAuditable)
                    {
                        deletedAuditable.UpdatedAtUtc = utcNow;
                    }
                }
            }
        }
    }
}
