using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Net.Http.Json;
using CleanArch.Application.UseCases.Events.CreateEvent;
using CleanArch.Application.UseCases.Events.GetEventDetail;
using CleanArch.Application.UseCases.Events.GetEventsList;
using CleanArch.Application.UseCases.Events.UpdateEvent;
using EventEntity = CleanArch.Domain.Entities.Event;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.IntegrationTests.Endpoints;

public class EventEndpointTests(CleanArchApiFactory factory)
{
    private const string EventsUrl = "/api/v1/Events";

    // Seeded by ApplicationContextSeed, in the "Musical" category.
    private static readonly Guid SeededEventId = new("e1a2b3c4-d5e6-4f70-8192-a3b4c5d6e701");

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    // The seeded "Musical" category. Not the first category of the list: other test classes, running in
    // parallel against the same database, create and delete categories.
    private static readonly Guid SeededCategoryId = new("b0f5c1a2-3d4e-4f60-8a71-92b3c4d5e602");

    private static Task<Guid> AnyCategoryIdAsync(HttpClient client) => Task.FromResult(SeededCategoryId);

    private static async Task<(Guid Id, CreateEventCommand Command)> CreateEventAsync(HttpClient client)
    {
        var command = new CreateEventCommand
        {
            Name = $"Evt-{Guid.NewGuid():N}"[..20],
            Description = "Integration test",
            Date = DateTime.UtcNow.Date.AddDays(30),
            CategoryId = await AnyCategoryIdAsync(client)
        };
        var response = await client.PostAsJsonAsync(EventsUrl, command, CancellationToken);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(CancellationToken));
        return (await response.Content.ReadFromJsonAsync<Guid>(CancellationToken), command);
    }

    [Fact]
    public async Task GetAll_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(EventsUrl, CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_ReturnsTheEvents_ByDate()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var events = await client.GetFromJsonAsync<GetEventsListResponse>(EventsUrl, CancellationToken);

        Assert.Contains(events!.Items, e => e.EventId == SeededEventId);
        Assert.Equal(events.Items.OrderBy(e => e.Date).Select(e => e.Date), events.Items.Select(e => e.Date));
    }

    [Fact]
    public async Task GetEventById_ReturnsTheEventWithItsCategory()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var detail = await client.GetFromJsonAsync<GetEventDetailResponse>($"{EventsUrl}/{SeededEventId}", CancellationToken);

        Assert.Equal("Guitar hits 2020", detail!.Name);
        Assert.Equal("Musical", detail.Category.Name);
    }

    [Fact]
    public async Task GetEventById_Unknown_Returns404()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var response = await client.GetAsync($"{EventsUrl}/{Guid.NewGuid()}", CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_PersistsTheEvent_AndNotifiesTheAdmin_ThenRejectsTheSameNameOnTheSameDayWith409()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var (id, command) = await CreateEventAsync(client);
        var detail = await client.GetFromJsonAsync<GetEventDetailResponse>($"{EventsUrl}/{id}", CancellationToken);
        var duplicate = await client.PostAsJsonAsync(EventsUrl, command, CancellationToken);

        Assert.Equal(command.Name, detail!.Name);
        Assert.Contains(command.Name, factory.Inbox.LastTo(CleanArchApiFactory.AdminEmail)!.Body);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Create_InThePast_Returns400()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var response = await client.PostAsJsonAsync(EventsUrl, new CreateEventCommand
        {
            Name = "Past",
            Date = DateTime.UtcNow.AddDays(-1),
            CategoryId = await AnyCategoryIdAsync(client)
        }, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(CancellationToken);
        Assert.Equal(EventEntity.ScheduledInThePast, problem!.Detail);
    }

    [Fact]
    public async Task Create_WithUnknownCategory_Returns400_OnTheCategoryField()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var response = await client.PostAsJsonAsync(EventsUrl, new CreateEventCommand
        {
            Name = "Orphan",
            Date = DateTime.UtcNow.AddDays(10),
            CategoryId = Guid.NewGuid()
        }, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(CancellationToken);
        Assert.Contains("CategoryId", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Update_IntoThePast_Returns400_AndKeepsTheDate()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);
        var (id, command) = await CreateEventAsync(client);

        var response = await client.PutAsJsonAsync(EventsUrl, new UpdateEventCommand
        {
            EventId = id,
            Name = command.Name,
            Date = DateTime.UtcNow.AddDays(-1),
            CategoryId = command.CategoryId
        }, CancellationToken);
        var detail = await client.GetFromJsonAsync<GetEventDetailResponse>($"{EventsUrl}/{id}", CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(command.Date, detail!.Date);
    }

    [Fact]
    public async Task Update_ChangesTheEvent_AndReturns204()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);
        var (id, command) = await CreateEventAsync(client);

        var response = await client.PutAsJsonAsync(EventsUrl, new UpdateEventCommand
        {
            EventId = id,
            Name = "Renamed",
            Date = command.Date,
            CategoryId = command.CategoryId
        }, CancellationToken);
        var detail = await client.GetFromJsonAsync<GetEventDetailResponse>($"{EventsUrl}/{id}", CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("Renamed", detail!.Name);
    }

    [Fact]
    public async Task Update_Unknown_Returns404()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var response = await client.PutAsJsonAsync(EventsUrl, new UpdateEventCommand
        {
            EventId = Guid.NewGuid(),
            Name = "Nobody",
            CategoryId = await AnyCategoryIdAsync(client)
        }, CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_RemovesTheEvent_ThenReturns404()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);
        var (id, _) = await CreateEventAsync(client);

        var deleted = await client.DeleteAsync($"{EventsUrl}/{id}", CancellationToken);
        var again = await client.DeleteAsync($"{EventsUrl}/{id}", CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }

    [Fact]
    public async Task Export_ReturnsACsvFile()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(CancellationToken);

        var response = await client.GetAsync($"{EventsUrl}/export", CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Equal("text/csv", response.Content.Headers.ContentType!.MediaType);
        Assert.StartsWith("EventId,Name,Date", (await response.Content.ReadAsStringAsync(CancellationToken)).TrimStart('﻿'));
    }
}

public class SwaggerEndpointTests(CleanArchApiFactory factory)
{
    [Fact]
    public async Task SwaggerDocument_IsNotPublished_OutsideDevelopment()
    {
        // Same database (already migrated); Production requires its secrets to start.
        using var production = factory.WithWebHostBuilder(builder => builder
            .UseEnvironment("Production")
            .UseSetting("JwtSettings:Key", new string('k', 64))
            .UseSetting("PublicUrls:Api", "https://api.example.com"));
        using var client = production.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SwaggerDocument_IsGenerated()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("GetEventsListResponse.Item", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
