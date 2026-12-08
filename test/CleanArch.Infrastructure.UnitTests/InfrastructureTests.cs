using System.Text;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Application.Contracts.Export;
using CleanArch.Application.Features.Events.Queries.GetEventsExport;
using CleanArch.Domain.Services.Mail;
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
    private static string[] ExportLines(List<EventExportRow> dtos) =>
        Encoding.UTF8.GetString(new CsvExporter().ExportEventsToCsv(dtos))
            .TrimStart('﻿')
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void ExportEventsToCsv_WritesHeaderAndOneRowPerEvent()
    {
        var id = Guid.NewGuid();

        var lines = ExportLines([new() { EventId = id, Name = "Rock night", Date = new DateTime(2027, 6, 1, 18, 30, 0) }]);

        Assert.Equal(2, lines.Length);
        Assert.Equal("EventId,Name,Date", lines[0]);
        Assert.StartsWith($"{id},Rock night,", lines[1]);
        Assert.Contains("2027", lines[1]);
    }

    [Fact]
    public void ExportEventsToCsv_QuotesFieldsContainingSeparators()
    {
        var lines = ExportLines([new() { EventId = Guid.NewGuid(), Name = "Rock, Pop", Date = DateTime.Today }]);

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
}
