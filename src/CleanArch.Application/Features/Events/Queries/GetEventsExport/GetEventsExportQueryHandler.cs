using MapsterMapper;
using CleanArch.Application.Contracts.Export;
using CleanArch.Application.Contracts.Data;
using CleanArch.Domain.Entities;
using CleanArch.Application.CQRS;

namespace CleanArch.Application.Features.Events.Queries.GetEventsExport;

public class GetEventsExportQueryHandler(
    IMapper mapper,
    IEventRepository eventRepository,
    ICsvExporter csvExporter)
    : IQueryHandler<GetEventsExportQuery, EventExportFileVm>
{
    public async Task<EventExportFileVm> Handle(GetEventsExportQuery request, CancellationToken cancellationToken)
    {
        var allEvents = mapper.Map<List<EventExportRow>>(await eventRepository.GetAllByDateAsync(cancellationToken));

        var fileData = csvExporter.ExportEventsToCsv(allEvents);

        var eventExportFileDto = new EventExportFileVm() { ContentType = "text/csv", Data = fileData, EventExportFileName = $"{Guid.NewGuid()}.csv" };

        return eventExportFileDto;
    }
}