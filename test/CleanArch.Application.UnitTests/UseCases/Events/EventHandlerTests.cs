using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;
using CleanArch.Application.Contracts.Export;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Application.Settings;
using CleanArch.Application.UseCases.Events;
using CleanArch.Application.UseCases.Events.CreateEvent;
using CleanArch.Application.UseCases.Events.DeleteEvent;
using CleanArch.Application.UseCases.Events.GetEventDetail;
using CleanArch.Application.UseCases.Events.GetEventsExport;
using CleanArch.Application.UseCases.Events.GetEventsList;
using CleanArch.Application.UseCases.Events.UpdateEvent;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Services.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace CleanArch.Application.UnitTests.UseCases.Events;

public class CreateEventHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private const string AdminEmail = "admin@example.com";

    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly Mock<ILogger<CreateEventHandler>> _logger = new();
    private readonly Guid _generatedId = Guid.NewGuid();

    public CreateEventHandlerTests()
    {
        // EF Core generates the Guid key when the event is added.
        _events.Setup(r => r.Add(It.IsAny<Event>())).Callback((Event e) => e.Id = _generatedId);
        _categories.Setup(r => r.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    private CreateEventHandler Handler(string adminEmail = AdminEmail) => new(
        new CreateEventValidator(),
        _events.Object,
        _categories.Object,
        _unitOfWork.Object,
        new TestClock(),
        _email.Object,
        Options.Create(new NotificationSettings { AdminEmail = adminEmail }),
        _logger.Object);

    private static CreateEventCommand Command() => new()
    {
        Name = "Rock night",
        Description = "Loud",
        Date = TestClock.Now.DateTime.AddDays(10),
        CategoryId = Guid.NewGuid()
    };

    [Fact]
    public async Task ValidCommand_SavesTheEvent_AndReturnsItsId()
    {
        var command = Command();

        var result = await Handler().HandleAsync(command, Ct);

        Assert.Equal(_generatedId, result.Value);
        _events.Verify(r => r.Add(It.Is<Event>(e =>
            e.Name == command.Name &&
            e.Description == command.Description &&
            e.Date == command.Date &&
            e.CategoryId == command.CategoryId)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ValidCommand_NotifiesTheConfiguredAdmin()
    {
        await Handler().HandleAsync(Command(), Ct);

        _email.Verify(s => s.SendEmailAsync(It.Is<MailRequest>(m =>
            m.ToEmail == AdminEmail &&
            m.Subject == "A new event was created" &&
            m.Body.Contains("Rock night"))), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task WithoutConfiguredAdmin_SendsNoEmail(string adminEmail)
    {
        var result = await Handler(adminEmail).HandleAsync(Command(), Ct);

        Assert.True(result.IsSuccess);
        _email.Verify(s => s.SendEmailAsync(It.IsAny<MailRequest>()), Times.Never);
    }

    [Fact]
    public async Task EmailFailure_IsLogged_AndDoesNotFailTheUseCase()
    {
        _email.Setup(s => s.SendEmailAsync(It.IsAny<MailRequest>())).ThrowsAsync(new InvalidOperationException("smtp down"));

        var result = await Handler().HandleAsync(Command(), Ct);

        Assert.True(result.IsSuccess);
        _logger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.Is<Exception>(e => e.Message == "smtp down"),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
    }

    [Fact]
    public async Task InvalidName_IsRefused_WithoutSaving()
    {
        var command = Command();
        command.Name = string.Empty;

        var result = await Handler().HandleAsync(command, Ct);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Contains(nameof(CreateEventCommand.Name), result.Error.Fields.Keys);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _email.Verify(s => s.SendEmailAsync(It.IsAny<MailRequest>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public async Task DateNotInTheFuture_IsRefusedByTheEntity(int minutesFromNow)
    {
        var command = Command();
        command.Date = TestClock.Now.DateTime.AddMinutes(minutesFromNow);

        var result = await Handler().HandleAsync(command, Ct);

        Assert.Equal(Error.Validation(Event.ScheduledInThePast), result.Error);
        _events.Verify(r => r.Add(It.IsAny<Event>()), Times.Never);
    }

    [Fact]
    public async Task UnknownCategory_IsRefused()
    {
        var command = Command();
        _categories.Setup(r => r.ExistsAsync(command.CategoryId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await Handler().HandleAsync(command, Ct);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Contains(nameof(CreateEventCommand.CategoryId), result.Error.Fields.Keys);
        _events.Verify(r => r.Add(It.IsAny<Event>()), Times.Never);
    }

    [Fact]
    public async Task SameNameOnTheSameDay_IsAConflict()
    {
        var command = Command();
        _events.Setup(r => r.ExistsWithNameOnDayAsync(command.Name, command.Date, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await Handler().HandleAsync(command, Ct);

        Assert.Equal(Error.Conflict(EventRules.DuplicateOnSameDay), result.Error);
        _events.Verify(r => r.Add(It.IsAny<Event>()), Times.Never);
    }
}

public class CreateEventValidatorTests
{
    private readonly CreateEventValidator _validator = new();

    [Fact]
    public void ValidCommand_IsValid() => Assert.True(_validator.Validate(new CreateEventCommand { Name = "Expo" }).IsValid);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingName_IsInvalid(string name) =>
        Assert.Contains(_validator.Validate(new CreateEventCommand { Name = name }).Errors, e => e.PropertyName == nameof(CreateEventCommand.Name));

    [Fact]
    public void NameLongerThan50_IsInvalid() =>
        Assert.Contains("Name must not exceed 50 characters.",
            _validator.Validate(new CreateEventCommand { Name = new string('x', 51) }).Errors.Select(e => e.ErrorMessage));
}

public class UpdateEventHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTime Now = TestClock.Now.DateTime;

    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly UpdateEventHandler _handler;

    public UpdateEventHandlerTests()
    {
        _categories.Setup(r => r.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _handler = new(new UpdateEventValidator(), _events.Object, _categories.Object, _unitOfWork.Object, new TestClock());
    }

    private Event Existing(DateTime date, string name = "Old")
    {
        var @event = TestEvents.On(date, name, description: "kept");
        _events.Setup(r => r.GetByIdAsync(@event.Id, It.IsAny<CancellationToken>())).ReturnsAsync(@event);
        return @event;
    }

    private static UpdateEventCommand ChangeOf(Event @event) => new()
    {
        EventId = @event.Id,
        Name = @event.Name,
        Date = @event.Date,
        CategoryId = @event.CategoryId
    };

    private void AssertNotSaved() => _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

    [Fact]
    public async Task ExistingEvent_IsChangedThroughTheEntity_AndSaved()
    {
        var @event = Existing(Now.AddDays(5));
        var command = ChangeOf(@event);
        command.Name = "New";
        command.Date = Now.AddDays(40);
        command.CategoryId = Guid.NewGuid();

        var result = await _handler.HandleAsync(command, Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(("New", command.Date, command.CategoryId, "kept"), (@event.Name, @event.Date, @event.CategoryId, @event.Description));
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MovingIntoThePast_IsRefused()
    {
        // The bug ADR 0004 fixes: the create validator checked the date, the update did not.
        var @event = Existing(Now.AddDays(5));
        var command = ChangeOf(@event);
        command.Date = Now.AddDays(-1);

        var result = await _handler.HandleAsync(command, Ct);

        Assert.Equal(Error.Validation(Event.ScheduledInThePast), result.Error);
        AssertNotSaved();
    }

    [Fact]
    public async Task PastEvent_CanStillBeRenamed()
    {
        var @event = Existing(Now.AddDays(-10));
        var command = ChangeOf(@event);
        command.Name = "Archived";

        var result = await _handler.HandleAsync(command, Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal("Archived", @event.Name);
    }

    [Fact]
    public async Task RenamingToAnotherEventOfTheSameDay_IsAConflict()
    {
        var @event = Existing(Now.AddDays(5));
        var command = ChangeOf(@event);
        command.Name = "Taken";
        _events.Setup(r => r.ExistsWithNameOnDayAsync("Taken", command.Date, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _handler.HandleAsync(command, Ct);

        Assert.Equal(Error.Conflict(EventRules.DuplicateOnSameDay), result.Error);
        Assert.Equal("Old", @event.Name);
        AssertNotSaved();
    }

    [Fact]
    public async Task KeepingItsOwnNameAndDay_IsNotAConflict()
    {
        var @event = Existing(Now.AddDays(5));
        _events.Setup(r => r.ExistsWithNameOnDayAsync(It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _handler.HandleAsync(ChangeOf(@event), Ct);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task UnknownCategory_IsRefused()
    {
        var @event = Existing(Now.AddDays(5));
        var command = ChangeOf(@event);
        command.CategoryId = Guid.NewGuid();
        _categories.Setup(r => r.ExistsAsync(command.CategoryId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await _handler.HandleAsync(command, Ct);

        Assert.Contains(nameof(UpdateEventCommand.CategoryId), result.Error.Fields.Keys);
        AssertNotSaved();
    }

    [Fact]
    public async Task UnknownEvent_IsNotFound()
    {
        var result = await _handler.HandleAsync(new UpdateEventCommand { EventId = Guid.NewGuid(), Name = "New" }, Ct);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        AssertNotSaved();
    }

    [Fact]
    public async Task InvalidName_IsRefused_BeforeLoadingTheEvent()
    {
        var result = await _handler.HandleAsync(new UpdateEventCommand { EventId = Guid.NewGuid(), Name = null }, Ct);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        _events.VerifyNoOtherCalls();
    }
}

public class DeleteEventHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly DeleteEventHandler _handler;

    public DeleteEventHandlerTests() => _handler = new(_events.Object, _unitOfWork.Object);

    [Fact]
    public async Task ExistingEvent_IsRemoved_AndSaved()
    {
        var existing = TestEvents.On(new DateTime(2027, 1, 1));
        _events.Setup(r => r.GetByIdAsync(existing.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        var result = await _handler.HandleAsync(existing.Id, Ct);

        Assert.True(result.IsSuccess);
        _events.Verify(r => r.Remove(existing), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UnknownEvent_IsNotFound()
    {
        var id = Guid.NewGuid();

        var result = await _handler.HandleAsync(id, Ct);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal($"Event {id} was not found.", result.Error.Message);
        _events.Verify(r => r.Remove(It.IsAny<Event>()), Times.Never);
    }
}

public class GetEventDetailHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IEventRepository> _events = new();

    [Fact]
    public async Task ExistingEvent_IsReturnedWithItsCategory()
    {
        var category = new Category { Id = Guid.NewGuid(), Name = "Concert" };
        var @event = TestEvents.On(new DateTime(2027, 3, 3), "Live", category.Id, "desc").WithCategory(category);
        _events.Setup(r => r.GetWithCategoryAsync(@event.Id, It.IsAny<CancellationToken>())).ReturnsAsync(@event);

        var result = await new GetEventDetailHandler(_events.Object).HandleAsync(@event.Id, Ct);

        Assert.Equal(
            new GetEventDetailResponse(@event.Id, "Live", "desc", @event.Date, category.Id, new GetEventDetailResponse.CategoryInfo(category.Id, "Concert")),
            result.Value);
    }

    [Fact]
    public async Task UnknownEvent_IsNotFound()
    {
        var result = await new GetEventDetailHandler(_events.Object).HandleAsync(Guid.NewGuid(), Ct);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }
}

public class GetEventsListHandlerTests
{
    [Fact]
    public async Task ReturnsTheEvents_InRepositoryOrder()
    {
        var early = TestEvents.On(new DateTime(2027, 1, 1), "Early");
        var late = TestEvents.On(new DateTime(2027, 12, 1), "Late");
        var events = new Mock<IEventRepository>();
        events.Setup(r => r.GetAllByDateAsync(It.IsAny<CancellationToken>())).ReturnsAsync([early, late]);

        var response = await new GetEventsListHandler(events.Object).HandleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(
            [new GetEventsListResponse.Item(early.Id, "Early", early.Date), new GetEventsListResponse.Item(late.Id, "Late", late.Date)],
            response.Items);
    }
}

public class GetEventsExportHandlerTests
{
    [Fact]
    public async Task ExportsTheEvents_AsACsvFile()
    {
        var @event = TestEvents.On(new DateTime(2027, 1, 1), "Live");
        var events = new Mock<IEventRepository>();
        events.Setup(r => r.GetAllByDateAsync(It.IsAny<CancellationToken>())).ReturnsAsync([@event]);
        var csv = new byte[] { 1, 2, 3 };
        var exporter = new Mock<ICsvExporter>();
        exporter.Setup(e => e.ExportEventsToCsv(It.Is<IReadOnlyList<EventExportRow>>(rows =>
            rows.SequenceEqual(new[] { new EventExportRow(@event.Id, "Live", @event.Date) })))).Returns(csv);

        var response = await new GetEventsExportHandler(events.Object, exporter.Object).HandleAsync(TestContext.Current.CancellationToken);

        Assert.Equal("text/csv", response.ContentType);
        Assert.Same(csv, response.Data);
        Assert.EndsWith(".csv", response.FileName);
    }
}
