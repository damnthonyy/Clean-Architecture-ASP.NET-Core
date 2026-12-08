namespace CleanArch.Application.Contracts.Export;

public interface ICsvExporter
{
    byte[] ExportEventsToCsv(IReadOnlyList<EventExportRow> rows);
}