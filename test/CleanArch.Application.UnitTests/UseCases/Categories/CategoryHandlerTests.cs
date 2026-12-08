using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;
using CleanArch.Application.UseCases.Categories.CreateCategory;
using CleanArch.Application.UseCases.Categories.DeleteCategory;
using CleanArch.Application.UseCases.Categories.GetCategoriesList;
using CleanArch.Application.UseCases.Categories.GetCategoriesListWithEvents;
using CleanArch.Application.UseCases.Categories.UpdateCategory;
using CleanArch.Domain.Entities;
using Moq;

namespace CleanArch.Application.UnitTests.UseCases.Categories;

public class CreateCategoryHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly CreateCategoryHandler _handler;

    public CreateCategoryHandlerTests() => _handler = new(new CreateCategoryValidator(), _categories.Object, _unitOfWork.Object);

    [Fact]
    public async Task NewName_IsSaved_AndItsIdReturned()
    {
        var id = Guid.NewGuid();
        _categories.Setup(r => r.Add(It.IsAny<Category>())).Callback((Category c) => c.Id = id);

        var result = await _handler.HandleAsync(new CreateCategoryCommand { Name = "Workshops" }, Ct);

        Assert.Equal(id, result.Value);
        _categories.Verify(r => r.Add(It.Is<Category>(c => c.Name == "Workshops")), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExistingName_IsAConflict()
    {
        _categories.Setup(r => r.ExistsWithNameAsync("Concert", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _handler.HandleAsync(new CreateCategoryCommand { Name = "Concert" }, Ct);

        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task MissingName_IsInvalid(string name)
    {
        var result = await _handler.HandleAsync(new CreateCategoryCommand { Name = name }, Ct);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(["Name is required."], result.Error.Fields[nameof(CreateCategoryCommand.Name)]);
    }

    [Fact]
    public async Task NameLongerThan50_IsInvalid()
    {
        var result = await _handler.HandleAsync(new CreateCategoryCommand { Name = new string('x', 51) }, Ct);

        Assert.Equal(["Name must not exceed 50 characters."], result.Error.Fields[nameof(CreateCategoryCommand.Name)]);
    }
}

public class UpdateCategoryHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly UpdateCategoryHandler _handler;

    public UpdateCategoryHandlerTests() => _handler = new(new UpdateCategoryValidator(), _categories.Object, _unitOfWork.Object);

    private Category Existing(string name = "Old")
    {
        var category = new Category { Id = Guid.NewGuid(), Name = name, Description = "kept" };
        _categories.Setup(r => r.GetByIdAsync(category.Id, It.IsAny<CancellationToken>())).ReturnsAsync(category);
        return category;
    }

    [Fact]
    public async Task ExistingCategory_IsRenamed_AndSaved()
    {
        var category = Existing();

        var result = await _handler.HandleAsync(new UpdateCategoryCommand { CategoryId = category.Id, Name = "New" }, Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal("New", category.Name);
        Assert.Equal("kept", category.Description);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task KeepingTheSameName_IsNotAConflict()
    {
        var category = Existing("Concert");
        _categories.Setup(r => r.ExistsWithNameAsync("Concert", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _handler.HandleAsync(new UpdateCategoryCommand { CategoryId = category.Id, Name = "Concert" }, Ct);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task NameOfAnotherCategory_IsAConflict()
    {
        var category = Existing();
        _categories.Setup(r => r.ExistsWithNameAsync("Concert", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _handler.HandleAsync(new UpdateCategoryCommand { CategoryId = category.Id, Name = "Concert" }, Ct);

        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal("Old", category.Name);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UnknownCategory_IsNotFound()
    {
        var result = await _handler.HandleAsync(new UpdateCategoryCommand { CategoryId = Guid.NewGuid(), Name = "New" }, Ct);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task InvalidName_IsRefused()
    {
        var result = await _handler.HandleAsync(new UpdateCategoryCommand { CategoryId = Guid.NewGuid(), Name = "" }, Ct);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        _categories.VerifyNoOtherCalls();
    }
}

public class DeleteCategoryHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly DeleteCategoryHandler _handler;

    public DeleteCategoryHandlerTests() => _handler = new(_categories.Object, _unitOfWork.Object);

    [Fact]
    public async Task ExistingCategory_IsRemoved_AndSaved()
    {
        var category = new Category { Id = Guid.NewGuid() };
        _categories.Setup(r => r.GetByIdAsync(category.Id, It.IsAny<CancellationToken>())).ReturnsAsync(category);

        var result = await _handler.HandleAsync(category.Id, Ct);

        Assert.True(result.IsSuccess);
        _categories.Verify(r => r.Remove(category), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UnknownCategory_IsNotFound()
    {
        var result = await _handler.HandleAsync(Guid.NewGuid(), Ct);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        _categories.Verify(r => r.Remove(It.IsAny<Category>()), Times.Never);
    }
}

public class GetCategoriesListHandlerTests
{
    [Fact]
    public async Task ReturnsTheCategories_InRepositoryOrder()
    {
        var concert = new Category { Id = Guid.NewGuid(), Name = "Concert" };
        var play = new Category { Id = Guid.NewGuid(), Name = "Play" };
        var categories = new Mock<ICategoryRepository>();
        categories.Setup(r => r.GetAllByNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync([concert, play]);

        var response = await new GetCategoriesListHandler(categories.Object).HandleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(
            [new GetCategoriesListResponse.Item(concert.Id, "Concert"), new GetCategoriesListResponse.Item(play.Id, "Play")],
            response.Items);
    }
}

public class GetCategoriesListWithEventsHandlerTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PassesIncludeHistory_AndMapsCategoriesWithTheirEvents(bool includeHistory)
    {
        var categoryId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var date = new DateTime(2027, 5, 1);
        var categories = new Mock<ICategoryRepository>();
        categories.Setup(r => r.GetAllWithEventsAsync(includeHistory, It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new Category
            {
                Id = categoryId,
                Name = "Concert",
                Events = [new Event("Live", null, date, categoryId, now: date.AddDays(-1)) { Id = eventId }]
            }
        ]);

        var response = await new GetCategoriesListWithEventsHandler(categories.Object).HandleAsync(
            new GetCategoriesListWithEventsQuery { IncludeHistory = includeHistory }, TestContext.Current.CancellationToken);

        var category = Assert.Single(response.Items);
        Assert.Equal(categoryId, category.CategoryId);
        Assert.Equal("Concert", category.Name);
        Assert.Equal([new GetCategoriesListWithEventsResponse.Event(eventId, "Live", date, categoryId)], category.Events);
    }
}
