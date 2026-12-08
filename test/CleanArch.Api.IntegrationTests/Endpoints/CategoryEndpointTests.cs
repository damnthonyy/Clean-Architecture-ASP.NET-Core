using System.Net;
using System.Net.Http.Json;
using CleanArch.Application.UseCases.Categories.CreateCategory;
using CleanArch.Application.UseCases.Categories.GetCategoriesList;
using CleanArch.Application.UseCases.Categories.GetCategoriesListWithEvents;

namespace CleanArch.Api.IntegrationTests.Endpoints;

public class CategoryEndpointTests(CleanArchApiFactory factory)
{
    private const string CategoriesUrl = "/api/v1/Category";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAllCategories_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"{CategoriesUrl}/all", CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAllCategories_ReturnsSeededCategories()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var categories = await client.GetFromJsonAsync<GetCategoriesListResponse>($"{CategoriesUrl}/all", CancellationToken);

        Assert.Subset(categories!.Items.Select(c => c.Name).ToHashSet(), new HashSet<string> { "Concert", "Musical", "Conference" });
    }

    [Fact]
    public async Task CreateCategory_PersistsCategory_AndRejectsDuplicateNameWith409()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);
        var name = $"Cat-{Guid.NewGuid():N}"[..20];

        var first = await client.PostAsJsonAsync(CategoriesUrl, new CreateCategoryCommand { Name = name }, CancellationToken);
        first.EnsureSuccessStatusCode();
        var id = await first.Content.ReadFromJsonAsync<Guid>(CancellationToken);

        var categories = await client.GetFromJsonAsync<GetCategoriesListResponse>($"{CategoriesUrl}/all", CancellationToken);

        var duplicate = await client.PostAsJsonAsync(CategoriesUrl, new CreateCategoryCommand { Name = name }, CancellationToken);

        Assert.Contains(new GetCategoriesListResponse.Item(id, name), categories!.Items);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("application/problem+json", duplicate.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task CreateCategory_WithoutName_Returns400()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var response = await client.PostAsJsonAsync(CategoriesUrl, new CreateCategoryCommand(), CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCategoriesWithEvents_ReturnsCategoriesWithTheirEvents()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var response = await client.GetFromJsonAsync<GetCategoriesListWithEventsResponse>(
            $"{CategoriesUrl}/allwithevents?includeHistory=true", CancellationToken);

        var musical = Assert.Single(response!.Items, c => c.Name == "Musical");
        Assert.Contains(musical.Events, e => e.Name == "Guitar hits 2020");
    }
}
