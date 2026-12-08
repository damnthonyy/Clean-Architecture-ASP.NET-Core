using CleanArch.Domain.Entities;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CleanArch.Persistence.IntegrationTests;

/// <summary>
/// xUnit creates a new instance per test, so each test gets a fresh <see cref="ApplicationDbContext"/>
/// inside a transaction that is rolled back afterwards: tests share the migrated database without
/// seeing each other's writes.
/// </summary>
public abstract class DatabaseTestBase(SqlServerContainer sqlServer) : IAsyncLifetime
{
    protected const string TestUserId = "integration-test-user";
    protected static readonly DateTime FixedUtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>An event on <paramref name="date"/>, scheduled the day before (so past dates are allowed).</summary>
    protected static Event ScheduledEvent(string name, DateTime date, Guid categoryId) =>
        new(name, null, date, categoryId, now: date.AddDays(-1));
    protected static readonly TimeProvider Clock = new FakeClock();

    private IDbContextTransaction _transaction;

    protected ApplicationDbContext DbContext { get; private set; }

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        DbContext = CreateContext(sqlServer.ConnectionString);
        _transaction = await DbContext.Database.BeginTransactionAsync(CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();
        await DbContext.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    // No EnableRetryOnFailure here: the retrying execution strategy rejects user-initiated transactions.
    internal static ApplicationDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ApplicationDbContext(options, new FakeLoggedInUser(), Clock);
    }

    private sealed class FakeLoggedInUser : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public string UserId => TestUserId;
    }

    private sealed class FakeClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => FixedUtcNow;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
