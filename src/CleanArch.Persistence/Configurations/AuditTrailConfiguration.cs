using CleanArch.Persistence.Auditing;
using CleanArch.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArch.Persistence.Configurations;

public class AuditTrailConfiguration : IEntityTypeConfiguration<AuditTrail>
{
    public void Configure(EntityTypeBuilder<AuditTrail> builder)
    {
        builder.ToTable("AuditTrails");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.UserId).HasMaxLength(AuditColumns.UserIdLength);
        builder.Property(a => a.Type).IsRequired().HasMaxLength(10);        // Create, Update, Delete
        builder.Property(a => a.TableName).IsRequired().HasMaxLength(128);  // SQL Server identifier limit
    }
}
