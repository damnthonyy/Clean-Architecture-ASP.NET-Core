namespace CleanArch.Application.Contracts.Export;

/// <summary>One line of the events CSV export.</summary>
public sealed record EventExportRow(Guid EventId, string Name, DateTime Date);
