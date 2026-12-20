using CleanArch.Persistence.Auditing;
using CleanArch.Domain.Entities;
using CleanArch.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Persistence.IntegrationTests.Repositories;

public class MigrationTests(SqlServerContainer sqlServer) : DatabaseTestBase(sqlServer)
{
    [Fact]
    public async Task Migrations_AreAllApplied()
    {
        var pending = await DbContext.Database.GetPendingMigrationsAsync(CancellationToken);

        Assert.Empty(pending);
    }

    [Fact]
    public async Task Migrations_SeedReferenceData_ButNoAccount()
    {
        Assert.Equal(3, await DbContext.Categories.CountAsync(CancellationToken));
        Assert.Equal(4, await DbContext.Events.CountAsync(CancellationToken));
        Assert.Equal(4, await DbContext.Set<IdentityRole>().CountAsync(CancellationToken));
        // Accounts are never created by migrations, so a deployed database has no known password (ADR 0015).
        Assert.Equal(0, await DbContext.Users.CountAsync(CancellationToken));
    }
}

public class UnitOfWorkIntegrationTests(SqlServerContainer sqlServer) : DatabaseTestBase(sqlServer)
{
    [Fact]
    public async Task Save_PersistsTheEntity_StampsAuditColumns_AndWritesAuditTrail()
    {
        var category = new Category { Name = "Workshops", Description = "Hands-on" };
        new CategoryRepository(DbContext, Clock).Add(category);

        await new UnitOfWork(DbContext).SaveChangesAsync(CancellationToken);

        DbContext.ChangeTracker.Clear();
        var reloaded = await new CategoryRepository(DbContext, Clock).GetByIdAsync(category.Id, CancellationToken);
        var audit = await DbContext.AuditTrails.SingleAsync(a => a.TableName == nameof(Category), CancellationToken);
        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal("Workshops", reloaded.Name);
        Assert.Equal(TestUserId, reloaded.CreatedBy);
        Assert.Equal(FixedUtcNow, reloaded.CreatedDate);
        Assert.Equal(AuditType.Create.ToString(), audit.Type);
        Assert.Equal(TestUserId, audit.UserId);
    }

    [Fact]
    public async Task ChangingATrackedEntity_IsSaved_AndStampsModifiedColumns()
    {
        var repository = new CategoryRepository(DbContext, Clock);
        var created = new Category { Name = "Before" };
        repository.Add(created);
        await new UnitOfWork(DbContext).SaveChangesAsync(CancellationToken);
        DbContext.ChangeTracker.Clear();

        var category = await repository.GetByIdAsync(created.Id, CancellationToken);
        category.Name = "After";
        await new UnitOfWork(DbContext).SaveChangesAsync(CancellationToken);

        DbContext.ChangeTracker.Clear();
        var reloaded = await repository.GetByIdAsync(created.Id, CancellationToken);
        Assert.Equal("After", reloaded.Name);
        Assert.Equal(TestUserId, reloaded.LastModifiedBy);
        Assert.Equal(FixedUtcNow, reloaded.LastModifiedDate);
    }

    [Fact]
    public async Task Remove_DeletesTheEntity()
    {
        var repository = new CategoryRepository(DbContext, Clock);
        var created = new Category { Name = "Temporary" };
        repository.Add(created);
        await new UnitOfWork(DbContext).SaveChangesAsync(CancellationToken);
        DbContext.ChangeTracker.Clear();

        repository.Remove(await repository.GetByIdAsync(created.Id, CancellationToken));
        await new UnitOfWork(DbContext).SaveChangesAsync(CancellationToken);

        DbContext.ChangeTracker.Clear();
        Assert.Null(await repository.GetByIdAsync(created.Id, CancellationToken));
    }

    [Fact]
    public async Task Save_IsAllOrNothing()
    {
        var category = new Category { Name = "Workshops" };
        new CategoryRepository(DbContext, Clock).Add(category);
        // Too long for the column: the whole save fails, including the valid category.
        new EventRepository(DbContext).Add(new Event(new string('x', 51), null, FixedUtcNow, category.Id, now: FixedUtcNow.AddDays(-1)));

        await Assert.ThrowsAsync<DbUpdateException>(() => new UnitOfWork(DbContext).SaveChangesAsync(CancellationToken));

        DbContext.ChangeTracker.Clear();
        Assert.False(await DbContext.Categories.AnyAsync(c => c.Name == "Workshops", CancellationToken));
    }
}

public class EntityConfigurationIntegrationTests(SqlServerContainer sqlServer) : DatabaseTestBase(sqlServer)
{
    [Theory]
    [InlineData("Categories", "Name", 50, false)]
    [InlineData("Events", "Name", 50, false)]
    [InlineData("Events", "CreatedBy", 450, true)]
    [InlineData("AuditTrails", "TableName", 128, false)]
    public async Task Columns_MatchTheBusinessLimits(string table, string column, int maxLength, bool nullable)
    {
        var rows = await DbContext.Database.SqlQuery<ColumnInfo>($"""
            SELECT CHARACTER_MAXIMUM_LENGTH AS MaxLength, CAST(CASE IS_NULLABLE WHEN 'YES' THEN 1 ELSE 0 END AS bit) AS Nullable
            FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = {table} AND COLUMN_NAME = {column}
            """).ToListAsync(CancellationToken);

        var info = Assert.Single(rows);
        Assert.Equal(maxLength, info.MaxLength);
        Assert.Equal(nullable, info.Nullable);
    }

    public sealed record ColumnInfo(int MaxLength, bool Nullable);
}

public class CategoryRepositoryIntegrationTests(SqlServerContainer sqlServer) : DatabaseTestBase(sqlServer)
{
    [Theory]
    [InlineData("Concert", true)]
    [InlineData("Unknown", false)]
    public async Task ExistsWithName_MatchesExistingNames(string name, bool expected)
    {
        var repository = new CategoryRepository(DbContext, Clock);

        Assert.Equal(expected, await repository.ExistsWithNameAsync(name, CancellationToken));
    }

    [Fact]
    public async Task GetAllWithEvents_FiltersPastEvents_InTheDatabase()
    {
        var category = await DbContext.Categories.FirstAsync(CancellationToken);
        DbContext.Events.Add(ScheduledEvent("Past", FixedUtcNow.Date.AddDays(-1), category.Id));
        DbContext.Events.Add(ScheduledEvent("Future", FixedUtcNow.Date.AddDays(1), category.Id));
        await DbContext.SaveChangesAsync(CancellationToken);
        DbContext.ChangeTracker.Clear();

        var repository = new CategoryRepository(DbContext, Clock);

        var upcoming = (await repository.GetAllWithEventsAsync(includePastEvents: false, CancellationToken)).Single(c => c.Id == category.Id);
        var all = (await repository.GetAllWithEventsAsync(includePastEvents: true, CancellationToken)).Single(c => c.Id == category.Id);

        Assert.DoesNotContain("Past", upcoming.Events.Select(e => e.Name));
        Assert.Contains("Future", upcoming.Events.Select(e => e.Name));
        Assert.Contains("Past", all.Events.Select(e => e.Name));
    }
}

public class EventRepositoryIntegrationTests(SqlServerContainer sqlServer) : DatabaseTestBase(sqlServer)
{
    [Fact]
    public async Task ExistsWithNameOnDay_TranslatesTheDateComparison_OnSqlServer()
    {
        var seeded = await DbContext.Events.FirstAsync(CancellationToken);
        var repository = new EventRepository(DbContext);

        Assert.True(await repository.ExistsWithNameOnDayAsync(seeded.Name, seeded.Date.Date.AddHours(3), CancellationToken));
        Assert.False(await repository.ExistsWithNameOnDayAsync(seeded.Name, seeded.Date.AddDays(1), CancellationToken));
    }

    [Fact]
    public async Task GetWithCategory_LoadsTheCategory_InOneQuery()
    {
        var seeded = await DbContext.Events.AsNoTracking().FirstAsync(CancellationToken);

        var @event = await new EventRepository(DbContext).GetWithCategoryAsync(seeded.Id, CancellationToken);

        Assert.Equal(seeded.CategoryId, @event.Category.Id);
    }
}
