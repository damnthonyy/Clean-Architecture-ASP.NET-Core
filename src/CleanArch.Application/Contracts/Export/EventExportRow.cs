namespace CleanArch.Application.Contracts.Export;

public class EventExportRow
{
    public Guid EventId { get; set; }
    public string Name { get; set; }
    public DateTime Date { get; set; }
}