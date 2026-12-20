using CleanArch.Domain.Common;

namespace CleanArch.Domain.Entities;

/// <summary>
/// A category groups events (for example "Musical" or "Conference").
/// </summary>
/// <remarks>
/// Unlike <see cref="Event"/>, a category has no rule to protect, so its properties can be set directly
/// and it has no methods. <see cref="BaseEntity{TKey}"/> adds the <c>Id</c> and the audit columns
/// (<c>CreatedBy</c>, <c>CreatedDate</c>, ...).
/// </remarks>
public class Category : BaseEntity<Guid>
{
    // ---------------------------------------------------------------------
    // Data: what a category holds.
    // ---------------------------------------------------------------------

    public string Name { get; set; }
    public string Description { get; set; }

    // ---------------------------------------------------------------------
    // Link to the events of this category.
    // ---------------------------------------------------------------------

    /// <summary>
    /// The events of this category. Loaded by EF Core only when a query asks for it, null otherwise.
    /// Deleting a category deletes its events (cascade, ADR 0010).
    /// </summary>
    public ICollection<Event> Events { get; set; }
}
