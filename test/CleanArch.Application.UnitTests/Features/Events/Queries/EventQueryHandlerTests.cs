using CleanArch.Application.Contracts.Infrastructure;
using CleanArch.Application.Contracts.Persistence;
using CleanArch.Application.Exceptions;
using CleanArch.Application.Features.Events.Queries.GetEventDetail;
using CleanArch.Application.Features.Events.Queries.GetEventsExport;
using CleanArch.Application.Features.Events.Queries.GetEventsList;
using CleanArch.Application.UnitTests.Common;
using CleanArch.Domain.Entities;
using Moq;

namespace CleanArch.Application.UnitTests.Features.Events.Queries;

public class GetEventsListQueryHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ReturnsEventsInRepositoryOrder_WithIdMappedToEventId()
    {
        var late = new Event { Id = Guid.NewGuid(), Name = "Late", Date = new DateTime(2027, 12, 1) };
        var early = new Event { Id = Guid.NewGuid(), Name = "Early", Date = new DateTime(2027, 1, 1) };
        var repository = new Mock<IEventRepository>();
        // The repository sorts by date.
        repository.Setup(r => r.GetAllByDateAsync(It.IsAny<CancellationToken>())).ReturnsAsync([early, late]);
        var handler = new GetEventsListQueryHandler(MapperFactory.Create(), repository.Object);

        var result = await handler.Handle(new GetEventsListQuery(), Ct);

        Assert.Equal(["Early", "Late"], result.Select(e => e.Name));
        Assert.Equal([early.Id, late.Id], result.Select(e => e.EventId));
    }

    [Fact]
    public async Task Handle_NoEvents_ReturnsEmptyList()
    {
        var repository = new Mock<IEventRepository>();
        repository.Setup(r => r.GetAllByDateAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var handler = new GetEventsListQueryHandler(MapperFactory.Create(), repository.Object);

        var result = await handler.Handle(new GetEventsListQuery(), Ct);

        Assert.Empty(result);
    }
}

public class GetEventDetailQueryHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IEventRepository> _events = new();
    private readonly GetEventDetailQueryHandler _handler;

    public GetEventDetailQueryHandlerTests()
    {
        _handler = new GetEventDetailQueryHandler(MapperFactory.Create(), _events.Object);
    }

    [Fact]
    public async Task Handle_ExistingEvent_ReturnsDetailWithCategory()
    {
        var category = new Category { Id = Guid.NewGuid(), Name = "Concert" };
        var @event = new Event { Id = Guid.NewGuid(), Name = "Live", Description = "desc", Date = new DateTime(2027, 3, 3), CategoryId = category.Id, Category = category };
        _events.Setup(r => r.GetWithCategoryAsync(@event.Id, It.IsAny<CancellationToken>())).ReturnsAsync(@event);

        var result = await _handler.Handle(new GetEventDetailQuery { Id = @event.Id }, Ct);

        Assert.Equal(@event.Id, result.EventId);
        Assert.Equal("Live", result.Name);
        Assert.Equal("desc", result.Description);
        Assert.Equal(@event.Date, result.Date);
        Assert.Equal(category.Id, result.CategoryId);
        Assert.Equal(category.Id, result.Category.Id);
        Assert.Equal("Concert", result.Category.Name);
    }

    [Fact]
    public async Task Handle_UnknownEvent_ThrowsNotFound()
    {
        _events.Setup(r => r.GetWithCategoryAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Event)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _handler.Handle(new GetEventDetailQuery { Id = Guid.NewGuid() }, Ct));
    }
}

public class GetEventsExportQueryHandlerTests
{
    [Fact]
    public async Task Handle_ExportsEventsInRepositoryOrder_AsCsvFile()
    {
        var late = new Event { Id = Guid.NewGuid(), Name = "Late", Date = new DateTime(2027, 12, 1) };
        var early = new Event { Id = Guid.NewGuid(), Name = "Early", Date = new DateTime(2027, 1, 1) };
        var repository = new Mock<IEventRepository>();
        // The repository sorts by date.
        repository.Setup(r => r.GetAllByDateAsync(It.IsAny<CancellationToken>())).ReturnsAsync([early, late]);

        List<EventExportDto> exported = null;
        var csvBytes = new byte[] { 1, 2, 3 };
        var exporter = new Mock<ICsvExporter>();
        exporter.Setup(e => e.ExportEventsToCsv(It.IsAny<List<EventExportDto>>()))
            .Callback<List<EventExportDto>>(dtos => exported = dtos)
            .Returns(csvBytes);

        var handler = new GetEventsExportQueryHandler(MapperFactory.Create(), repository.Object, exporter.Object);

        var result = await handler.Handle(new GetEventsExportQuery(), TestContext.Current.CancellationToken);

        Assert.Equal("text/csv", result.ContentType);
        Assert.Same(csvBytes, result.Data);
        Assert.EndsWith(".csv", result.EventExportFileName);
        Assert.Equal([early.Id, late.Id], exported.Select(e => e.EventId));
    }
}
