using CleanArch.Persistence.Auditing;
using CleanArch.Application.Contracts.Data;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Domain.Entities;
using CleanArch.Persistence.Context;
using CleanArch.Persistence.Identity;
using CleanArch.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Newtonsoft.Json;

namespace CleanArch.Persistence.UnitTests.Repositories;

public class AuditTrailTests : RepositoryTestBase
{
    [Fact]
    public async Task Update_WritesUpdateAudit_WithTheChangedColumnOnly()
    {
        var repository = new CategoryRepository(DbContext, Clock);
        var created = new Category { Name = "Before", Description = "unchanged" };
        repository.Add(created);
        await DbContext.SaveChangesAsync(Ct);
        DbContext.ChangeTracker.Clear();

        var category = await repository.GetByIdAsync(created.Id, Ct);
        category.Name = "After";
        await new UnitOfWork(DbContext).SaveChangesAsync(Ct);

        var audit = await DbContext.AuditTrails.SingleAsync(a => a.Type == AuditType.Update.ToString(), Ct);
        var oldValues = JsonConvert.DeserializeObject<Dictionary<string, object>>(audit.OldValues);
        var newValues = JsonConvert.DeserializeObject<Dictionary<string, object>>(audit.NewValues);
        Assert.Equal(nameof(Category), audit.TableName);
        Assert.Contains(category.Id.ToString(), audit.PrimaryKey);
        Assert.Equal("After", newValues["Name"]);
        Assert.Contains("Name", oldValues.Keys);
        // Change tracking records the columns that changed (plus the modification stamp), not every column of the row.
        Assert.Equivalent(new[] { "Name", "LastModifiedBy", "LastModifiedDate" },
            JsonConvert.DeserializeObject<List<string>>(audit.AffectedColumns), strict: true);
        Assert.DoesNotContain("Description", newValues.Keys);
    }

    [Fact]
    public async Task Remove_WritesDeleteAudit_WithOldValuesOnly()
    {
        var repository = new CategoryRepository(DbContext, Clock);
        var created = new Category { Name = "Doomed" };
        repository.Add(created);
        await DbContext.SaveChangesAsync(Ct);
        DbContext.ChangeTracker.Clear();

        repository.Remove(await repository.GetByIdAsync(created.Id, Ct));
        await new UnitOfWork(DbContext).SaveChangesAsync(Ct);

        var audit = await DbContext.AuditTrails.SingleAsync(a => a.Type == AuditType.Delete.ToString(), Ct);
        Assert.Contains("Doomed", audit.OldValues);
        Assert.Equal(FixedUtcNow, audit.DateTime);
        Assert.Null(audit.NewValues);
        Assert.Null(audit.AffectedColumns);
    }

    [Fact]
    public async Task SaveChanges_WithoutLoggedInUser_SkipsAuditTrail()
    {
        var anonymous = new Mock<ICurrentUser>();
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(new DateTimeOffset(FixedUtcNow));
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"anon-{Guid.NewGuid()}")
            .Options;
        await using var context = new ApplicationDbContext(options, anonymous.Object, clock.Object);

        var added = new Category { Name = "Anon" };
        new CategoryRepository(context, clock.Object).Add(added);
        await new UnitOfWork(context).SaveChangesAsync(Ct);

        Assert.Equal(0, await context.AuditTrails.CountAsync(Ct));
        Assert.Null(added.CreatedBy);
        Assert.Equal(FixedUtcNow, added.CreatedDate);
    }
}

public class PersistenceServiceRegistrationTests
{
    [Fact]
    public void AddPersistenceServices_RegistersRepositories()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string> { ["ConnectionStrings:CleanArchConnectionString"] = "Server=unused" })
            .Build();

        var services = new ServiceCollection().AddPersistenceServices(configuration);

        var registered = services.Select(d => (d.ServiceType, d.ImplementationType)).ToList();
        Assert.Contains((typeof(ICategoryRepository), typeof(CategoryRepository)), registered);
        Assert.Contains((typeof(IEventRepository), typeof(EventRepository)), registered);
        Assert.Contains((typeof(IUnitOfWork), typeof(UnitOfWork)), registered);
        Assert.Contains(services, d => d.ServiceType == typeof(ApplicationDbContext));
        Assert.Contains((typeof(IAccountStore), typeof(AccountStore)), registered);
    }
}
