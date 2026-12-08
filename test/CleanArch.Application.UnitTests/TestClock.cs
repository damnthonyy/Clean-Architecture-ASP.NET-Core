namespace CleanArch.Application.UnitTests;

/// <summary>A clock stopped at <see cref="Now"/>, in UTC.</summary>
public sealed class TestClock : TimeProvider
{
    public static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
