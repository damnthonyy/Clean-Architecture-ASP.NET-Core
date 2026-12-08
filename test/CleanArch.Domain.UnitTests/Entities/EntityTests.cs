using System.ComponentModel.DataAnnotations;
using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Enum;

namespace CleanArch.Domain.UnitTests.Entities;

public class EntityTests
{
    [Fact]
    public void Entities_AreAuditableAndKeyed()
    {
        Assert.IsAssignableFrom<AuditableEntity>(new Category());
        Assert.IsAssignableFrom<IHasKey<Guid>>(new Category());
        Assert.IsAssignableFrom<AuditableEntity>(new Event());
        Assert.IsAssignableFrom<IHasKey<Guid>>(new Event());
        Assert.IsAssignableFrom<IHasKey<int>>(new AuditTrail());
    }

    [Fact]
    public void BaseEntity_Id_IsMarkedAsKey()
    {
        var idProperty = typeof(BaseEntity<Guid>).GetProperty(nameof(BaseEntity<Guid>.Id))!;

        Assert.NotEmpty(idProperty.GetCustomAttributes(typeof(KeyAttribute), false));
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
