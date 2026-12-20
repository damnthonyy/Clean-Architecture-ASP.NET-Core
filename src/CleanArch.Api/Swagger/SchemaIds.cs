namespace CleanArch.Api.Swagger;

/// <summary>
/// Swagger schema names. Use case outputs nest their item types (<c>GetEventsListResponse.Item</c>);
/// the default name, <c>Item</c>, would clash between use cases.
/// </summary>
public static class SchemaIds
{
    public static string For(Type type)
    {
        if (type.IsNested)
        {
            return $"{For(type.DeclaringType!)}.{type.Name}";
        }

        if (type.IsGenericType)
        {
            var name = type.Name[..type.Name.IndexOf('`')];
            return $"{name}Of{string.Join("And", type.GetGenericArguments().Select(For))}";
        }

        return type.Name;
    }
}
