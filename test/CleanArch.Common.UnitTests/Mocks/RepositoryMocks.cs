using CleanArch.Application.Contracts.Persistence;
using CleanArch.Domain.Entities;
using Moq;

namespace CleanArch.Common.UnitTests.Mocks;

public static class RepositoryMocks
{
    public static Mock<ICategoryRepository> GetCategoryRepository()
    {
        var concertGuid = Guid.NewGuid();
        var musicalGuid = Guid.NewGuid();
        var playGuid = Guid.NewGuid();
        var conferenceGuid = Guid.NewGuid();

        var categories = new List<Category>
        {
            new Category
            {
                Id = concertGuid,
                Name = "Concerts"
            },
            new Category
            {
                Id = musicalGuid,
                Name = "Musicals"
            },
            new Category
            {
                Id = conferenceGuid,
                Name = "Conferences"
            },
             new Category
            {
                Id = playGuid,
                Name = "Plays"
            }
        };

        var mockCategoryRepository = new Mock<ICategoryRepository>();
        mockCategoryRepository.Setup(repo => repo.GetAllByNameAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => categories.OrderBy(c => c.Name).ToList());

        mockCategoryRepository.Setup(repo => repo.Add(It.IsAny<Category>()))
            .Callback((Category category) => categories.Add(category));

        mockCategoryRepository.Setup(repo => repo.ExistsWithNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string name, CancellationToken _) => categories.Any(c => c.Name == name));

        return mockCategoryRepository;
    }
}
