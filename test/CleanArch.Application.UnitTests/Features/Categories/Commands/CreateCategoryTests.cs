using CleanArch.Application.Contracts.Persistence;
using CleanArch.Application.Features.Categories.Commands.CreateCategory;
using CleanArch.Application.UnitTests.Common;
using CleanArch.Common.UnitTests.Mocks;
using MapsterMapper;
using Moq;

namespace CleanArch.Application.UnitTests.Features.Categories.Commands;

public class CreateCategoryTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly IMapper _mapper = MapperFactory.Create();
    private readonly Mock<ICategoryRepository> _mockCategoryRepository = RepositoryMocks.GetCategoryRepository();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    [Fact]
    public async Task Handle_ValidCategory_AddedToCategoriesRepo()
    {
        var handler = new CreateCategoryCommandHandler(_mapper, _mockCategoryRepository.Object, _unitOfWork.Object);

        var response = await handler.Handle(new CreateCategoryCommand { Name = "Test" }, Ct);

        var allCategories = await _mockCategoryRepository.Object.GetAllByNameAsync(Ct);
        Assert.Equal(5, allCategories.Count);
        Assert.True(response.Success);
        Assert.Equal("Test", response.Category.Name);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_EmptyName_ReturnsValidationErrors()
    {
        var handler = new CreateCategoryCommandHandler(_mapper, _mockCategoryRepository.Object, _unitOfWork.Object);

        var response = await handler.Handle(new CreateCategoryCommand { Name = string.Empty }, Ct);

        var allCategories = await _mockCategoryRepository.Object.GetAllByNameAsync(Ct);
        Assert.False(response.Success);
        Assert.NotEmpty(response.ValidationErrors);
        Assert.Equal(4, allCategories.Count);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
