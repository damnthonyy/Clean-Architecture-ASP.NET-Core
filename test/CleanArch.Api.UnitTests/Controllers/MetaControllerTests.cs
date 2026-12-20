using CleanArch.Api.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.UnitTests.Controllers;

public class MetaControllerTests
{
    [Fact]
    public void Info_ReturnsVersionAndLastUpdate()
    {
        var result = new MetaController().Info();

        var text = Assert.IsType<string>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.StartsWith("Version: ", text);
        Assert.Contains("Last Updated: ", text);
    }
}
