using CleanArch.Api.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace CleanArch.Api.UnitTests.Configuration;

public class JwtSigningKeyTests
{
    private const string ValidKey = "a-signing-key-that-is-long-enough-0123456789";

    private static IConfiguration Configuration(string key) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string> { [JwtSigningKey.ConfigurationKey] = key })
            .Build();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Ensure_InDevelopment_WithoutKey_GeneratesTemporaryKey(string key)
    {
        var configuration = Configuration(key);

        var generated = JwtSigningKey.Ensure(configuration, new Environment(Environments.Development));

        Assert.True(generated);
        Assert.True(Convert.FromBase64String(configuration[JwtSigningKey.ConfigurationKey]!).Length >= JwtSigningKey.MinimumLengthInBytes);
    }

    [Fact]
    public void Ensure_InDevelopment_GeneratesADifferentKeyEachTime()
    {
        var first = Configuration(null);
        var second = Configuration(null);

        JwtSigningKey.Ensure(first, new Environment(Environments.Development));
        JwtSigningKey.Ensure(second, new Environment(Environments.Development));

        Assert.NotEqual(first[JwtSigningKey.ConfigurationKey], second[JwtSigningKey.ConfigurationKey]);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Ensure_OutsideDevelopment_WithoutKey_Throws(string environmentName)
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            JwtSigningKey.Ensure(Configuration(null), new Environment(environmentName)));

        Assert.Contains("JwtSettings__Key", ex.Message);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void Ensure_WithTooShortKey_Throws(string environmentName)
    {
        Assert.Throws<InvalidOperationException>(() =>
            JwtSigningKey.Ensure(Configuration("too-short"), new Environment(environmentName)));
    }

    [Fact]
    public void Ensure_WithValidKey_KeepsIt()
    {
        var configuration = Configuration(ValidKey);

        var generated = JwtSigningKey.Ensure(configuration, new Environment(Environments.Production));

        Assert.False(generated);
        Assert.Equal(ValidKey, configuration[JwtSigningKey.ConfigurationKey]);
    }

    private sealed class Environment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "CleanArch.Api";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
