using CleanArch.Domain.Enums;
using CleanArch.Persistence.Context.Seeds.Identity;
using CleanArch.Persistence.Auditing;
using CleanArch.Domain.Entities;
using CleanArch.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Persistence.UnitTests.Repositories;

public class SeedDataTests : RepositoryTestBase
{
    [Fact]
    public void SeedIds_AreDistinct_AndCoverEveryRole()
    {
        string[] roleIds = [SeedIds.SuperAdminRole, SeedIds.AdminRole, SeedIds.ModeratorRole, SeedIds.BasicRole];

        Assert.Equal(roleIds.Length, roleIds.Distinct().Count());
        Assert.Equal(roleIds.Length, System.Enum.GetNames<Roles>().Length);
        Assert.NotEqual(SeedIds.SuperAdminUser, SeedIds.BasicUser);
    }

    [Fact]
    public async Task Model_SeedsApplicationAndIdentityData()
    {
        Assert.Equal(3, await DbContext.Categories.CountAsync(Ct));
        Assert.Equal(4, await DbContext.Events.CountAsync(Ct));
        Assert.Equal(4, await DbContext.Set<IdentityRole>().CountAsync(Ct));
        Assert.Equal(2, await DbContext.Users.CountAsync(Ct));
    }

    [Fact]
    public async Task SeededRoles_UseUpperCaseNormalizedNames_SoRoleManagerCanFindThem()
    {
        var basic = await DbContext.Set<IdentityRole>().SingleAsync(r => r.Id == SeedIds.BasicRole, Ct);

        Assert.Equal("BASIC", basic.NormalizedName);
    }

    [Fact]
    public async Task SeededUsers_HaveSecurityStamp()
    {
        var users = await DbContext.Users.ToListAsync(Ct);

        Assert.All(users, u => Assert.False(string.IsNullOrEmpty(u.SecurityStamp)));
    }
}

public class UnitOfWorkTests : RepositoryTestBase
{
    [Fact]
    public async Task Add_IsNotSaved_UntilTheUnitOfWorkSaves()
    {
        var repository = new CategoryRepository(DbContext, Clock);

        repository.Add(new Category { Name = "Workshops" });

        Assert.Equal(3, await DbContext.Categories.CountAsync(Ct));
        await new UnitOfWork(DbContext).SaveChangesAsync(Ct);
        Assert.Equal(4, await DbContext.Categories.CountAsync(Ct));
    }

    [Fact]
    public async Task Save_StampsAuditColumns_AndWritesTheAuditTrail()
    {
        var category = new Category { Name = "Workshops" };
        new CategoryRepository(DbContext, Clock).Add(category);

        await new UnitOfWork(DbContext).SaveChangesAsync(Ct);

        var audit = await DbContext.AuditTrails.SingleAsync(Ct);
        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal("unit-test-user", category.CreatedBy);
        Assert.Equal(FixedUtcNow, category.CreatedDate);
        Assert.Equal(nameof(Category), audit.TableName);
        Assert.Equal(AuditType.Create.ToString(), audit.Type);
        Assert.Equal("unit-test-user", audit.UserId);
    }

    [Fact]
    public async Task Save_WritesEveryChangeOfTheUseCase_AtOnce()
    {
        var categories = new CategoryRepository(DbContext, Clock);
        var events = new EventRepository(DbContext);
        var category = new Category { Name = "Workshops" };

        categories.Add(category);
        events.Add(ScheduledEvent("Intro", FixedUtcNow.AddDays(10), category.Id));
        await new UnitOfWork(DbContext).SaveChangesAsync(Ct);

        Assert.Equal(2, await DbContext.AuditTrails.CountAsync(Ct));
        Assert.Equal(5, await DbContext.Events.CountAsync(Ct));
    }

    [Fact]
    public async Task Remove_DeletesTheEntity()
    {
        var repository = new CategoryRepository(DbContext, Clock);
        var category = new Category { Name = "Temporary" };
        repository.Add(category);
        await new UnitOfWork(DbContext).SaveChangesAsync(Ct);
        DbContext.ChangeTracker.Clear();

        repository.Remove(await repository.GetByIdAsync(category.Id, Ct));
        await new UnitOfWork(DbContext).SaveChangesAsync(Ct);

        Assert.Null(await repository.GetByIdAsync(category.Id, Ct));
    }
}

public class CategoryRepositoryTests : RepositoryTestBase
{
    [Theory]
    [InlineData("Concert", true)]
    [InlineData("Unknown", false)]
    public async Task ExistsWithName_MatchesExistingNames(string name, bool expected)
    {
        var repository = new CategoryRepository(DbContext, Clock);

        Assert.Equal(expected, await repository.ExistsWithNameAsync(name, Ct));
    }

    [Fact]
    public async Task Exists_MatchesExistingIds()
    {
        var seeded = await DbContext.Categories.AsNoTracking().FirstAsync(Ct);
        var repository = new CategoryRepository(DbContext, Clock);

        Assert.True(await repository.ExistsAsync(seeded.Id, Ct));
        Assert.False(await repository.ExistsAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task GetAllByName_IsSorted_AndDetached()
    {
        var repository = new CategoryRepository(DbContext, Clock);

        var categories = await repository.GetAllByNameAsync(Ct);

        Assert.Equal(3, categories.Count);
        Assert.Equal(categories.Select(c => c.Name).Order(), categories.Select(c => c.Name));
        Assert.Empty(DbContext.ChangeTracker.Entries());
    }

    [Fact]
    public async Task GetById_ReturnsATrackedEntity_SoChangesAreSaved()
    {
        var seeded = await DbContext.Categories.AsNoTracking().FirstAsync(Ct);
        var repository = new CategoryRepository(DbContext, Clock);

        var category = await repository.GetByIdAsync(seeded.Id, Ct);

        Assert.Equal(EntityState.Unchanged, DbContext.Entry(category).State);
        Assert.Null(await repository.GetByIdAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task GetAllWithEvents_ExcludesPastEvents_UnlessHistoryRequested()
    {
        var category = await DbContext.Categories.FirstAsync(Ct);
        DbContext.Events.Add(ScheduledEvent("Past", FixedUtcNow.Date.AddDays(-1), category.Id));
        DbContext.Events.Add(ScheduledEvent("Future", FixedUtcNow.Date.AddDays(1), category.Id));
        await DbContext.SaveChangesAsync(Ct);
        DbContext.ChangeTracker.Clear();

        var repository = new CategoryRepository(DbContext, Clock);

        var upcoming = (await repository.GetAllWithEventsAsync(includePastEvents: false, Ct)).Single(c => c.Id == category.Id);
        var all = (await repository.GetAllWithEventsAsync(includePastEvents: true, Ct)).Single(c => c.Id == category.Id);

        Assert.DoesNotContain("Past", upcoming.Events.Select(e => e.Name));
        Assert.Contains("Future", upcoming.Events.Select(e => e.Name));
        Assert.Contains("Past", all.Events.Select(e => e.Name));
    }
}

public class EventRepositoryTests : RepositoryTestBase
{
    [Fact]
    public async Task ExistsWithNameOnDay_DetectsSameNameOnSameDay()
    {
        var seeded = await DbContext.Events.FirstAsync(Ct);
        var repository = new EventRepository(DbContext);

        Assert.True(await repository.ExistsWithNameOnDayAsync(seeded.Name, seeded.Date.Date.AddHours(3), Ct));
        Assert.False(await repository.ExistsWithNameOnDayAsync(seeded.Name, seeded.Date.AddDays(1), Ct));
    }

    [Fact]
    public async Task GetAllByDate_IsSortedByDate_AndDetached()
    {
        var repository = new EventRepository(DbContext);

        var events = await repository.GetAllByDateAsync(Ct);

        Assert.Equal(4, events.Count);
        Assert.Equal(events.Select(e => e.Date).Order(), events.Select(e => e.Date));
        Assert.Empty(DbContext.ChangeTracker.Entries());
    }

    [Fact]
    public async Task GetWithCategory_LoadsTheCategory()
    {
        var seeded = await DbContext.Events.AsNoTracking().FirstAsync(Ct);
        var repository = new EventRepository(DbContext);

        var @event = await repository.GetWithCategoryAsync(seeded.Id, Ct);

        Assert.NotNull(@event.Category);
        Assert.Equal(seeded.CategoryId, @event.Category.Id);
        Assert.Null(await repository.GetWithCategoryAsync(Guid.NewGuid(), Ct));
    }
}
