namespace CleanArch.Application.UseCases.Events.CreateEvent;

public class CreateEventCommand
{
    public string Name { get; set; }
    public string Description { get; set; }
    public DateTime Date { get; set; }
    public Guid CategoryId { get; set; }
}
