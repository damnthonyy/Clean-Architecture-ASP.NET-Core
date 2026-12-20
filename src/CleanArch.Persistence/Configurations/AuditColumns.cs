using CleanArch.Domain.Common;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArch.Persistence.Configurations;

internal static class AuditColumns
{
    /// <summary>Same length as the Identity user id that CreatedBy and LastModifiedBy hold.</summary>
    public const int UserIdLength = 450;

    public static void ConfigureAuditColumns<T>(this EntityTypeBuilder<T> builder) where T : AuditableEntity
    {
        builder.Property(e => e.CreatedBy).HasMaxLength(UserIdLength);
        builder.Property(e => e.LastModifiedBy).HasMaxLength(UserIdLength);
    }
}
