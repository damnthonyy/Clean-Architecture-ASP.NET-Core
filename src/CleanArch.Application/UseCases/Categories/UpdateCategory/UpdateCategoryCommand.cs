namespace CleanArch.Application.UseCases.Categories.UpdateCategory;

public class UpdateCategoryCommand
{
    public Guid CategoryId { get; set; }
    public string Name { get; set; }
}
