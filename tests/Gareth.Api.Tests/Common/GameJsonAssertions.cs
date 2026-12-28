using System.Text.Json;

namespace Gareth.Api.Tests.Common;

public static class GameJsonAssertions
{
    public static async Task<JsonElement> ReadGameJsonAsync(this HttpResponseMessage response) =>
        await response.ReadGameContentAsAsync<JsonElement>();

    public static async Task ShouldContainNoNullsAsync(this HttpResponseMessage response, params string[] acceptedNullPaths) =>
        (await response.ReadGameJsonAsync()).ShouldContainNoNulls(acceptedNullPaths);

    public static void ShouldContainNoNulls(this JsonElement element, params string[] acceptedNullPaths) =>
        NullPathsOf(element, "$").Except(acceptedNullPaths).Should()
            .BeEmpty("the client dereferences every field it reads without a null check");

    private static IEnumerable<string> NullPathsOf(JsonElement element, string path) => element.ValueKind switch
    {
        JsonValueKind.Null => [path],
        JsonValueKind.Object => element.EnumerateObject()
            .SelectMany(property => NullPathsOf(property.Value, $"{path}.{property.Name}")),
        JsonValueKind.Array => element.EnumerateArray()
            .SelectMany((item, index) => NullPathsOf(item, $"{path}[{index}]")),
        _ => [],
    };
}
