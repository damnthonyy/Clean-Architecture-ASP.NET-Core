using Microsoft.Extensions.Logging;
using Microsoft.FeatureManagement;
using System.Text;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Application.Contracts.Export;
using CleanArch.Infrastructure.Export;
using CleanArch.Infrastructure.Identity;
using CleanArch.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace CleanArch.Infrastructure.UnitTests;

public class CsvExporterTests
{
    private static string[] ExportLines(List<EventExportRow> rows) =>
        Encoding.UTF8.GetString(new CsvExporter().ExportEventsToCsv(rows))
            .TrimStart('﻿')
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void ExportEventsToCsv_WritesHeaderAndOneRowPerEvent()
    {
        var id = Guid.NewGuid();

        var lines = ExportLines([new(id, "Rock night", new DateTime(2027, 6, 1, 18, 30, 0))]);

        Assert.Equal(2, lines.Length);
        Assert.Equal("EventId,Name,Date", lines[0]);
        Assert.StartsWith($"{id},Rock night,", lines[1]);
        Assert.Contains("2027", lines[1]);
    }

    [Fact]
    public void ExportEventsToCsv_QuotesFieldsContainingSeparators()
    {
        var lines = ExportLines([new(Guid.NewGuid(), "Rock, Pop", DateTime.Today)]);

        Assert.Contains("\"Rock, Pop\"", lines[1]);
    }

    [Fact]
    public void ExportEventsToCsv_EmptyList_WritesAtMostTheHeader()
    {
        var lines = ExportLines([]);

        Assert.True(lines.Length == 0 || lines is ["EventId,Name,Date"]);
    }
}

public class InfrastructureServiceRegistrationTests
{
    [Fact]
    public void AddInfrastructureServices_RegistersServices_AndBindsMailSettings()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["MailSettings:Mail"] = "noreply@example.com",
                ["MailSettings:Host"] = "smtp.example.com",
                ["MailSettings:Port"] = "2525",
                ["JwtSettings:Issuer"] = "issuer"
            })
            .Build();

        using var provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(configuration)
            .AddInfrastructureServices(configuration)
            .BuildServiceProvider();

        var mail = provider.GetRequiredService<IOptions<MailSettings>>().Value;
        Assert.IsType<EmailService>(provider.GetService<IEmailService>());
        Assert.IsType<CsvExporter>(provider.GetService<ICsvExporter>());
        Assert.Equal("noreply@example.com", mail.Mail);
        Assert.Equal("smtp.example.com", mail.Host);
        Assert.Equal(2525, mail.Port);
        Assert.IsType<JwtAccessTokenIssuer>(provider.GetService<IAccessTokenIssuer>());
        Assert.Equal("issuer", provider.GetRequiredService<IOptions<JwtSettings>>().Value.Issuer);
    }

    private static ServiceProvider Build(Dictionary<string, string> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(configuration)
            .AddInfrastructureServices(configuration)
            .BuildServiceProvider();
    }

    [Fact]
    public void WithEmailEnabled_IncompleteMailSettings_FailAtStartup()
    {
        using var provider = Build(new() { ["FeatureManagement:EnableEmailService"] = "true", ["MailSettings:Host"] = "smtp.example.com" });

        var error = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("MailSettings", error.Message);
    }

    [Fact]
    public void WithEmailDisabled_MailSettingsAreNotRequired()
    {
        using var provider = Build(new() { ["FeatureManagement:EnableEmailService"] = "false" });

        provider.GetRequiredService<IStartupValidator>().Validate();
    }
}

public class EmailServiceTests
{
    [Fact]
    public async Task WithEmailDisabled_TheEmailIsLogged_NotSent()
    {
        var features = new Mock<IFeatureManager>();
        features.Setup(f => f.IsEnabledAsync(FeatureFlags.EnableEmailService)).ReturnsAsync(false);
        var logger = new Mock<ILogger<EmailService>>();
        // No SMTP server behind these settings: sending would throw.
        var service = new EmailService(Options.Create(new MailSettings { Host = "invalid.invalid", Port = 1 }), features.Object, logger.Object);

        await service.SendEmailAsync(new MailRequest { ToEmail = "jane@example.com", Subject = "Hi", Body = "link https://x/confirm" });

        logger.Verify(l => l.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("https://x/confirm")),
            null,
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
    }
}
