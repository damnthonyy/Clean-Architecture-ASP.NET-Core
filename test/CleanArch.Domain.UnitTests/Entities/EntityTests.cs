using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Enum;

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

    [Fact]
    public void RoleConstants_AreDistinct_AndCoverEveryRole()
    {
        string[] roleIds = [Constants.SuperAdmin, Constants.Admin, Constants.Moderator, Constants.Basic];

        Assert.Equal(roleIds.Length, roleIds.Distinct().Count());
        Assert.Equal(roleIds.Length, System.Enum.GetNames<Roles>().Length);
        Assert.NotEqual(Constants.SuperAdminUser, Constants.BasicUser);
    }
}
