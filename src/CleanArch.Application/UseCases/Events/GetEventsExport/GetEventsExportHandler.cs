using CleanArch.Application.Contracts.Data;
using CleanArch.Application.Contracts.Export;

namespace CleanArch.Application.UseCases.Events.GetEventsExport;

public class GetEventsExportHandler(IEventRepository events, ICsvExporter csvExporter)
{
    public async Task<GetEventsExportResponse> HandleAsync(CancellationToken cancellationToken = default)
    {
        var all = await events.GetAllByDateAsync(cancellationToken);
        var rows = all.Select(e => new EventExportRow(e.Id, e.Name, e.Date)).ToList();

        return new GetEventsExportResponse($"{Guid.NewGuid()}.csv", "text/csv", csvExporter.ExportEventsToCsv(rows));
    }
}
