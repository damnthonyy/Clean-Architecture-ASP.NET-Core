using System.Net;
using System.Net.Http.Json;
using CleanArch.Application.UseCases.Categories.CreateCategory;
using CleanArch.Application.UseCases.Categories.GetCategoriesList;
using CleanArch.Application.UseCases.Categories.GetCategoriesListWithEvents;
using CleanArch.Application.UseCases.Categories.UpdateCategory;

namespace CleanArch.Api.IntegrationTests.Endpoints;

public class CategoryEndpointTests(CleanArchApiFactory factory)
{
    private const string CategoriesUrl = "/api/v1/Categories";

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

    private static async Task<Guid> CreateCategoryAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync(CategoriesUrl, new CreateCategoryCommand { Name = name }, CancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(CancellationToken);
    }

    private static string NewName() => $"Cat-{Guid.NewGuid():N}"[..20];

    [Fact]
    public async Task UpdateCategory_RenamesIt_AndRejectsTheNameOfAnotherWith409()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);
        var id = await CreateCategoryAsync(client, NewName());
        var newName = NewName();

        var renamed = await client.PutAsJsonAsync(CategoriesUrl, new UpdateCategoryCommand { CategoryId = id, Name = newName }, CancellationToken);
        var clash = await client.PutAsJsonAsync(CategoriesUrl, new UpdateCategoryCommand { CategoryId = id, Name = "Concert" }, CancellationToken);
        var categories = await client.GetFromJsonAsync<GetCategoriesListResponse>($"{CategoriesUrl}/all", CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
        Assert.Contains(new GetCategoriesListResponse.Item(id, newName), categories!.Items);
    }

    [Fact]
    public async Task UpdateCategory_Unknown_Returns404()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var response = await client.PutAsJsonAsync(CategoriesUrl, new UpdateCategoryCommand { CategoryId = Guid.NewGuid(), Name = NewName() }, CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCategory_RemovesIt_ThenReturns404()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);
        var id = await CreateCategoryAsync(client, NewName());

        var deleted = await client.DeleteAsync($"{CategoriesUrl}/{id}", CancellationToken);
        var again = await client.DeleteAsync($"{CategoriesUrl}/{id}", CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }
}
