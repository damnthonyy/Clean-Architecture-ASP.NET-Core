using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;
using CleanArch.Application.Contracts.Export;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Application.Settings;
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
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly Mock<ILogger<CreateEventHandler>> _logger = new();
    private readonly Guid _generatedId = Guid.NewGuid();

    public CreateEventHandlerTests()
    {
        // EF Core generates the Guid key when the event is added.
        _events.Setup(r => r.Add(It.IsAny<Event>())).Callback((Event e) => e.Id = _generatedId);
    }

    private CreateEventHandler Handler(string adminEmail = AdminEmail) => new(
        new CreateEventValidator(new TestClock()),
        _events.Object,
        _unitOfWork.Object,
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
    public async Task InvalidCommand_IsRefused_WithoutSaving()
    {
        var command = Command();
        command.Name = string.Empty;
        command.Date = TestClock.Now.DateTime.AddDays(-1);

        var result = await Handler().HandleAsync(command, Ct);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Contains(nameof(CreateEventCommand.Name), result.Error.Fields.Keys);
        Assert.Contains(nameof(CreateEventCommand.Date), result.Error.Fields.Keys);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _email.Verify(s => s.SendEmailAsync(It.IsAny<MailRequest>()), Times.Never);
    }

    [Fact]
    public async Task SameNameOnTheSameDay_IsAConflict()
    {
        var command = Command();
        _events.Setup(r => r.ExistsWithNameOnDayAsync(command.Name, command.Date, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await Handler().HandleAsync(command, Ct);

        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        _events.Verify(r => r.Add(It.IsAny<Event>()), Times.Never);
    }
}

public class CreateEventValidatorTests
{
    private readonly CreateEventValidator _validator = new(new TestClock());

    private static CreateEventCommand Valid() => new() { Name = "Expo", Date = TestClock.Now.DateTime.AddMinutes(1) };

    [Fact]
    public void ValidCommand_IsValid() => Assert.True(_validator.Validate(Valid()).IsValid);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingName_IsInvalid(string name)
    {
        var command = Valid();
        command.Name = name;

        Assert.Contains(_validator.Validate(command).Errors, e => e.PropertyName == nameof(CreateEventCommand.Name));
    }

    [Fact]
    public void NameLongerThan50_IsInvalid()
    {
        var command = Valid();
        command.Name = new string('x', 51);

        Assert.Contains("Name must not exceed 50 characters.", _validator.Validate(command).Errors.Select(e => e.ErrorMessage));
    }

    [Fact]
    public void PastDate_IsInvalid()
    {
        var command = Valid();
        command.Date = TestClock.Now.DateTime.AddMinutes(-1);

        Assert.Contains(_validator.Validate(command).Errors, e => e.PropertyName == nameof(CreateEventCommand.Date));
    }
}

public class UpdateEventHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly UpdateEventHandler _handler;

    public UpdateEventHandlerTests() => _handler = new(new UpdateEventValidator(), _events.Object, _unitOfWork.Object);

    [Fact]
    public async Task ExistingEvent_IsChangedInPlace_AndSaved()
    {
        var existing = new Event { Id = Guid.NewGuid(), Name = "Old", Description = "kept", Date = new DateTime(2027, 1, 1), CategoryId = Guid.NewGuid() };
        _events.Setup(r => r.GetByIdAsync(existing.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        var command = new UpdateEventCommand { EventId = existing.Id, Name = "New", Date = new DateTime(2027, 2, 2), CategoryId = Guid.NewGuid() };

        var result = await _handler.HandleAsync(command, Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal("New", existing.Name);
        Assert.Equal(command.Date, existing.Date);
        Assert.Equal(command.CategoryId, existing.CategoryId);
        Assert.Equal("kept", existing.Description);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UnknownEvent_IsNotFound()
    {
        var result = await _handler.HandleAsync(new UpdateEventCommand { EventId = Guid.NewGuid(), Name = "New" }, Ct);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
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
        var existing = new Event { Id = Guid.NewGuid() };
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
        var @event = new Event { Id = Guid.NewGuid(), Name = "Live", Description = "desc", Date = new DateTime(2027, 3, 3), CategoryId = category.Id, Category = category };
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
        var early = new Event { Id = Guid.NewGuid(), Name = "Early", Date = new DateTime(2027, 1, 1) };
        var late = new Event { Id = Guid.NewGuid(), Name = "Late", Date = new DateTime(2027, 12, 1) };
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
        var @event = new Event { Id = Guid.NewGuid(), Name = "Live", Date = new DateTime(2027, 1, 1) };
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
