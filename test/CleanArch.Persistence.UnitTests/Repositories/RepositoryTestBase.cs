using CleanArch.Domain.Entities;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Persistence.UnitTests.Repositories;

/// <summary>
/// xUnit creates a new instance per test, so each test gets a fresh in-memory
/// <see cref="ApplicationDbContext"/> with the HasData seed applied.
/// </summary>
public abstract class RepositoryTestBase : IDisposable
{
    protected static readonly DateTime FixedUtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>An event on <paramref name="date"/>, scheduled the day before (so past dates are allowed).</summary>
    protected static Event ScheduledEvent(string name, DateTime date, Guid categoryId) =>
        new(name, null, date, categoryId, now: date.AddDays(-1));
    protected static readonly TimeProvider Clock = new FakeClock();

    protected RepositoryTestBase()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"CleanArch-{Guid.NewGuid()}")
            .Options;

        DbContext = new ApplicationDbContext(options, new FakeLoggedInUser(), Clock);
        DbContext.Database.EnsureCreated();
    }

    protected ApplicationDbContext DbContext { get; }

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        DbContext.Dispose();
        GC.SuppressFinalize(this);
    }

    private sealed class FakeLoggedInUser : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public string UserId => "unit-test-user";
    }

    private sealed class FakeClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => FixedUtcNow;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
