namespace CleanArch.Application.UseCases.Events.GetEventDetail;

public sealed record GetEventDetailResponse(
    Guid EventId,
    string Name,
    string Description,
    DateTime Date,
    Guid CategoryId,
    GetEventDetailResponse.CategoryInfo Category)
{
    public sealed record CategoryInfo(Guid Id, string Name);
}
