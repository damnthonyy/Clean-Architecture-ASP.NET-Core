using System.Net;
using System.Net.Http.Json;
using CleanArch.Application.UseCases.Categories.CreateCategory;
using CleanArch.Application.UseCases.Events.UpdateEvent;

namespace CleanArch.Api.IntegrationTests.Endpoints;

/// <summary>Role-based access (ADR 0014): Basic users read, Moderators and above also write.</summary>
public class AuthorizationTests(CleanArchApiFactory factory)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public static TheoryData<string> ReadUrls =>
    [
        "/api/v1/Categories/all",
        "/api/v1/Categories/allwithevents",
        "/api/v1/Events",
        "/api/v1/Events/export",
    ];

    [Theory]
    [MemberData(nameof(ReadUrls))]
    public async Task BasicUser_CanRead(string url)
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CleanArchApiFactory.SeededBasicEmail, CancellationToken);

        var response = await client.GetAsync(url, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task BasicUser_CannotWrite_AndGetsA403Problem()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CleanArchApiFactory.SeededBasicEmail, CancellationToken);

        HttpResponseMessage[] responses =
        [
            await client.PostAsJsonAsync("/api/v1/Categories", new CreateCategoryCommand { Name = "Forbidden" }, CancellationToken),
            await client.PutAsJsonAsync("/api/v1/Events", new UpdateEventCommand { EventId = Guid.NewGuid(), Name = "Forbidden" }, CancellationToken),
            await client.DeleteAsync($"/api/v1/Events/{Guid.NewGuid()}", CancellationToken),
            await client.DeleteAsync($"/api/v1/Categories/{Guid.NewGuid()}", CancellationToken),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
        Assert.Equal("application/problem+json", responses[0].Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Anonymous_GetsA401Problem()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/Events", CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task AccountRoutes_AreVersioned()
    {
        using var client = factory.CreateClient();
        var command = new { Email = CleanArchApiFactory.SeededEmail, Password = CleanArchApiFactory.SeededPassword };

        var versioned = await client.PostAsJsonAsync("/api/v1/account/authenticate", command, CancellationToken);
        var unversioned = await client.PostAsJsonAsync("/api/account/authenticate", command, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, versioned.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unversioned.StatusCode);
    }
}
