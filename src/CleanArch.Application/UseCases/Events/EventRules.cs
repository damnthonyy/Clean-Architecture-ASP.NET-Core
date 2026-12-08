namespace CleanArch.Application.UseCases.Events;

/// <summary>Limits shared by the event use cases. The database columns match them (EventConfiguration).</summary>
public static class EventRules
{
    public const int NameMaxLength = 50;
}
