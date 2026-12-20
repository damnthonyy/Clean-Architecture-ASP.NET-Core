using CleanArch.Api.Swagger;
using CleanArch.Application.UseCases.Categories.GetCategoriesList;
using CleanArch.Application.UseCases.Events.GetEventsList;

namespace CleanArch.Api.UnitTests.Swagger;

public class SchemaIdsTests
{
    [Fact]
    public void TopLevelType_KeepsItsName() =>
        Assert.Equal("GetEventsListResponse", SchemaIds.For(typeof(GetEventsListResponse)));

    [Fact]
    public void NestedTypes_ArePrefixedWithTheirParent_SoTheyDoNotClash()
    {
        Assert.Equal("GetEventsListResponse.Item", SchemaIds.For(typeof(GetEventsListResponse.Item)));
        Assert.Equal("GetCategoriesListResponse.Item", SchemaIds.For(typeof(GetCategoriesListResponse.Item)));
    }

    [Fact]
    public void GenericTypes_NameTheirArguments()
    {
        Assert.Equal("ListOfGetEventsListResponse.Item", SchemaIds.For(typeof(List<GetEventsListResponse.Item>)));
        Assert.Equal("DictionaryOfStringAndInt32", SchemaIds.For(typeof(Dictionary<string, int>)));
    }
}
