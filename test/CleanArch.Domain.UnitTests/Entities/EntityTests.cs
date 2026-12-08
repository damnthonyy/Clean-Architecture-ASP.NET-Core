using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;

namespace CleanArch.Domain.UnitTests.Entities;

public class EntityTests
{
    [Fact]
    public void Entities_AreAuditable()
    {
        Assert.IsAssignableFrom<AuditableEntity>(new Category());
        Assert.True(typeof(AuditableEntity).IsAssignableFrom(typeof(Event)));
    }

    [Fact]
    public void BaseEntity_HasNoPersistenceAttribute()
    {
        // Keys and column rules are declared in Persistence/Configurations (ADR 0010).
        var idProperty = typeof(BaseEntity<Guid>).GetProperty(nameof(BaseEntity<Guid>.Id))!;

        Assert.Empty(idProperty.GetCustomAttributes(inherit: true));
    }
}
