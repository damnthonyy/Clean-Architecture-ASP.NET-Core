namespace CleanArch.Application.Contracts.Export;

public interface ICsvExporter
{
    byte[] ExportEventsToCsv(List<EventExportRow> rows);
}