using CleanArch.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArch.Persistence.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    /// <summary>Matches the limit enforced by the event validators.</summary>
    public const int NameMaxLength = 50;

    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name).IsRequired().HasMaxLength(NameMaxLength);

        // Deleting a category deletes its events.
        builder.HasOne(e => e.Category)
            .WithMany(c => c.Events)
            .HasForeignKey(e => e.CategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.ConfigureAuditColumns();
    }
}
