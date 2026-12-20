using CleanArch.Persistence.Auditing;
using CleanArch.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Persistence.Context;

public class AuditableContext(DbContextOptions options) : IdentityContext(options)
{
    public DbSet<AuditTrail> AuditTrails { get; set; }

    /// <summary>
    /// Columns whose values never reach the audit trail (ADR 0015): a hash or a token copied there in clear
    /// would be readable by anyone who can read the audit. A change is still recorded, without its values.
    /// </summary>
    private static readonly HashSet<(Type Entity, string Column)> SensitiveColumns =
    [
        (typeof(ApplicationUser), nameof(ApplicationUser.PasswordHash)),
        (typeof(ApplicationUser), nameof(ApplicationUser.SecurityStamp)),
        (typeof(IdentityUserToken<string>), nameof(IdentityUserToken<string>.Value)),
    ];

    /// <summary>
    /// Saves changes and writes <see cref="AuditTrail"/> rows attributed to <paramref name="userId"/>, dated <paramref name="utcNow"/>.
    /// Deliberately not an overload of SaveChangesAsync: a parameterless <c>SaveChangesAsync()</c> call
    /// used to bind to it and bypass the audit-column stamping in ApplicationDbContext.
    /// </summary>
    protected async Task<int> SaveChangesWithAuditAsync(string userId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var auditEntries = OnBeforeSaveChanges(userId, utcNow);
        var result = await base.SaveChangesAsync(cancellationToken);
        await OnAfterSaveChanges(auditEntries, utcNow, cancellationToken);
        return result;
    }

    private List<AuditEntry> OnBeforeSaveChanges(string userId, DateTime utcNow)
    {
        ChangeTracker.DetectChanges();
        var auditEntries = new List<AuditEntry>();
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is AuditTrail || entry.State == EntityState.Detached || entry.State == EntityState.Unchanged)
                continue;

            var auditEntry = new AuditEntry(entry);
            auditEntry.TableName = entry.Entity.GetType().Name;
            auditEntry.UserId = userId;
            auditEntries.Add(auditEntry);
            foreach (var property in entry.Properties)
            {
                if (property.IsTemporary)
                {
                    auditEntry.TemporaryProperties.Add(property);
                    continue;
                }

                string propertyName = property.Metadata.Name;
                if (property.Metadata.IsPrimaryKey())
                {
                    auditEntry.KeyValues[propertyName] = property.CurrentValue;
                    continue;
                }

                if (SensitiveColumns.Contains((entry.Entity.GetType(), propertyName)))
                {
                    if (entry.State == EntityState.Modified && property.IsModified)
                    {
                        auditEntry.ChangedColumns.Add(propertyName);
                        auditEntry.AuditType = AuditType.Update;
                    }
                    continue;
                }

                switch (entry.State)
                {
                    case EntityState.Added:
                        auditEntry.AuditType = AuditType.Create;
                        auditEntry.NewValues[propertyName] = property.CurrentValue;
                        break;

                    case EntityState.Deleted:
                        auditEntry.AuditType = AuditType.Delete;
                        auditEntry.OldValues[propertyName] = property.OriginalValue;
                        break;

                    case EntityState.Modified:
                        if (property.IsModified)
                        {
                            auditEntry.ChangedColumns.Add(propertyName);
                            auditEntry.AuditType = AuditType.Update;
                            auditEntry.OldValues[propertyName] = property.OriginalValue;
                            auditEntry.NewValues[propertyName] = property.CurrentValue;
                        }
                        break;
                }
            }
        }
        foreach (var auditEntry in auditEntries.Where(e => !e.HasTemporaryProperties))
        {
            AuditTrails.Add(auditEntry.ToAudit(utcNow));
        }
        return auditEntries.Where(e => e.HasTemporaryProperties).ToList();
    }

    private Task OnAfterSaveChanges(List<AuditEntry> auditEntries, DateTime utcNow, CancellationToken cancellationToken)
    {
        if (auditEntries == null || auditEntries.Count == 0)
            return Task.CompletedTask;

        foreach (var auditEntry in auditEntries)
        {
            foreach (var prop in auditEntry.TemporaryProperties)
            {
                if (prop.Metadata.IsPrimaryKey())
                {
                    auditEntry.KeyValues[prop.Metadata.Name] = prop.CurrentValue;
                }
                else
                {
                    auditEntry.NewValues[prop.Metadata.Name] = prop.CurrentValue;
                }
            }
            AuditTrails.Add(auditEntry.ToAudit(utcNow));
        }
        // Persist only the completed audit rows; don't audit the audit rows themselves.
        return base.SaveChangesAsync(cancellationToken);
    }
}