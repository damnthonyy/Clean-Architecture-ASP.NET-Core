namespace CleanArch.Application.UseCases.Categories.GetCategoriesListWithEvents;

public class GetCategoriesListWithEventsQuery
{
    /// <summary>Include events whose date is past.</summary>
    public bool IncludeHistory { get; set; }
}
