using CleanArch.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArch.Persistence.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    /// <summary>Matches the limit enforced by the category validators.</summary>
    public const int NameMaxLength = 50;

    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).IsRequired().HasMaxLength(NameMaxLength);

        builder.ConfigureAuditColumns();
    }
}
