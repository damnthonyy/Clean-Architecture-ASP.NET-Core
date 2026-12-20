namespace CleanArch.Application.UseCases.Events.UpdateEvent;

public class UpdateEventCommand
{
    public Guid EventId { get; set; }
    public string Name { get; set; }
    public DateTime Date { get; set; }
    public Guid CategoryId { get; set; }
}
