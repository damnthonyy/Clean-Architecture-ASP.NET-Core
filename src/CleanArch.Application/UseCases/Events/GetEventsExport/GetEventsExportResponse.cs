namespace CleanArch.Application.UseCases.Events.GetEventsExport;

public sealed record GetEventsExportResponse(string FileName, string ContentType, byte[] Data);
