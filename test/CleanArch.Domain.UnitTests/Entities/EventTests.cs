using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;

namespace CleanArch.Domain.UnitTests.Entities;

public class EventTests
{
    private static readonly DateTime Now = new(2026, 6, 15, 12, 0, 0);
    private static readonly Guid CategoryId = Guid.NewGuid();

    private static Event NewEvent(DateTime? date = null) =>
        new("Rock night", "Loud", date ?? Now.AddDays(10), CategoryId, Now);

    [Fact]
    public void NewEvent_KeepsWhatItWasGiven()
    {
        var @event = NewEvent();

        Assert.Equal("Rock night", @event.Name);
        Assert.Equal("Loud", @event.Description);
        Assert.Equal(Now.AddDays(10), @event.Date);
        Assert.Equal(CategoryId, @event.CategoryId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NewEvent_NotInTheFuture_IsRefused(int minutesFromNow)
    {
        var error = Assert.Throws<DomainException>(() => NewEvent(Now.AddMinutes(minutesFromNow)));

        Assert.Equal(Event.ScheduledInThePast, error.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NewEvent_WithoutName_IsRefused(string name)
    {
        var error = Assert.Throws<DomainException>(() => new Event(name, null, Now.AddDays(1), CategoryId, Now));

        Assert.Equal(Event.NameRequired, error.Message);
    }

    [Fact]
    public void NewEvent_WithoutCategory_IsRefused()
    {
        var error = Assert.Throws<DomainException>(() => new Event("Rock night", null, Now.AddDays(1), Guid.Empty, Now));

        Assert.Equal(Event.CategoryRequired, error.Message);
    }

    [Fact]
    public void Reschedule_ToTheFuture_MovesTheEvent()
    {
        var @event = NewEvent();

        @event.Reschedule(Now.AddDays(20), Now);

        Assert.Equal(Now.AddDays(20), @event.Date);
    }

    [Fact]
    public void Reschedule_IntoThePast_IsRefused_AndKeepsTheDate()
    {
        var @event = NewEvent();

        Assert.Throws<DomainException>(() => @event.Reschedule(Now.AddDays(-1), Now));
        Assert.Equal(Now.AddDays(10), @event.Date);
    }

    [Fact]
    public void Reschedule_ToTheSameDate_IsAllowed_EvenOnceTheEventIsPast()
    {
        var @event = NewEvent();
        var later = Now.AddDays(30);

        @event.Reschedule(@event.Date, later);
        @event.Rename("Rock night, the return");

        Assert.Equal(Now.AddDays(10), @event.Date);
        Assert.Equal("Rock night, the return", @event.Name);
    }

    [Fact]
    public void Rename_WithoutName_IsRefused_AndKeepsTheName()
    {
        var @event = NewEvent();

        Assert.Throws<DomainException>(() => @event.Rename(" "));
        Assert.Equal("Rock night", @event.Name);
    }

    [Fact]
    public void ChangeCategory_MovesTheEvent_ButNotToNoCategory()
    {
        var @event = NewEvent();
        var other = Guid.NewGuid();

        @event.ChangeCategory(other);

        Assert.Equal(other, @event.CategoryId);
        Assert.Throws<DomainException>(() => @event.ChangeCategory(Guid.Empty));
    }

    [Fact]
    public void Properties_CannotBeSetFromOutside()
    {
        // The rules above would be pointless if `@event.Date = ...` compiled.
        Assert.All(typeof(Event).GetProperties().Where(p => p.DeclaringType == typeof(Event)),
            p => Assert.False(p.SetMethod?.IsPublic ?? false, p.Name));
    }
}
