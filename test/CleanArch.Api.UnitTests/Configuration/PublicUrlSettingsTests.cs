using CleanArch.Api.Configuration;

namespace CleanArch.Api.UnitTests.Configuration;

public class PublicUrlSettingsTests
{
    [Theory]
    [InlineData("https://api.example.com", true)]
    [InlineData("http://localhost:8080", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("api.example.com", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("ftp://api.example.com", false)]
    public void IsValid_AcceptsOnlyAbsoluteHttpUrls(string api, bool expected)
    {
        Assert.Equal(expected, PublicUrlSettings.IsValid(new PublicUrlSettings { Api = api }));
    }
}
