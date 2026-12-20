using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CleanArch.Api.IntegrationTests;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Application.UseCases.Account.Authenticate;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;

// One SQL Server container and one in-process API host, shared by every test in the assembly.
[assembly: AssemblyFixture(typeof(CleanArchApiFactory))]

namespace CleanArch.Api.IntegrationTests;

/// <summary>
/// Hosts the real API in-process (<see cref="WebApplicationFactory{TEntryPoint}"/>) against a throwaway
/// SQL Server container. Program.cs applies the EF Core migrations on startup, so the database comes up
/// with the same schema and seed data as a real deployment. Requires a running Docker engine.
/// Emails are enabled but go to <see cref="Inbox"/> instead of an SMTP server.
/// </summary>
public sealed class CleanArchApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Seeded by IdentityContext (see DefaultUser).
    public const string SeededEmail = "superadmin@gmail.com";
    public const string SeededPassword = "Password@123";
    // Seeded with the Basic role only: may read, may not write.
    public const string SeededBasicEmail = "basicuser@gmail.com";
    public const string AdminEmail = "admin@example.com";

    private readonly MsSqlContainer _sqlServer =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private string _connectionString;

    public FakeInbox Inbox { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await _sqlServer.StartAsync();

        _connectionString = new SqlConnectionStringBuilder(_sqlServer.GetConnectionString())
        {
            InitialCatalog = "CleanArchApiTests"
        }.ConnectionString;

        // Forces the host to start, which runs the migrations in Program.cs.
        using var _ = CreateClient();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting (not ConfigureAppConfiguration) so the values are visible while Program.cs
        // builds its service collection, not only after the host is built.
        builder.UseSetting("ConnectionStrings:CleanArchConnectionString", _connectionString);
        builder.UseSetting("ConnectionStrings:CleanArchIdentityConnectionString", _connectionString);
        builder.UseSetting("FeatureManagement:EnableEmailService", "true");
        builder.UseSetting("Notifications:AdminEmail", AdminEmail);
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<IEmailService>(Inbox)));
    }

    /// <summary>A client signed in as the seeded SuperAdmin.</summary>
    public Task<HttpClient> CreateAuthenticatedClientAsync(CancellationToken cancellationToken = default) =>
        CreateAuthenticatedClientAsync(SeededEmail, cancellationToken);

    public async Task<HttpClient> CreateAuthenticatedClientAsync(string email, CancellationToken cancellationToken = default)
    {
        var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/account/authenticate",
            new AuthenticateCommand { Email = email, Password = SeededPassword }, cancellationToken);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<AuthenticateResponse>(cancellationToken);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.JWToken);
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlServer.DisposeAsync();
    }
}

/// <summary>Keeps the emails the API sends, so tests can read them (a confirmation link, for instance).</summary>
public sealed class FakeInbox : IEmailService
{
    private readonly ConcurrentQueue<MailRequest> _sent = new();

    public Task SendEmailAsync(MailRequest request)
    {
        _sent.Enqueue(request);
        return Task.CompletedTask;
    }

    /// <summary>The last email sent to <paramref name="email"/>, or <c>null</c>.</summary>
    public MailRequest LastTo(string email) => _sent.LastOrDefault(m => m.ToEmail == email);
}
