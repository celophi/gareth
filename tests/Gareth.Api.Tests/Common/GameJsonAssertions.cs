using System.Text.Json;
using System.Text.Json.Nodes;

namespace Gareth.Api.Tests.Common;

public static class GameJsonAssertions
{
    public static async Task<JsonElement> ReadGameJsonAsync(this HttpResponseMessage response) =>
        await response.ReadGameContentAsAsync<JsonElement>();

    public static async Task ShouldBeOkWithJsonAsync(this HttpResponseMessage response, string expectedJson)
    {
        response.ShouldBeOk();

        var actual = await response.Content.ReadAsStringAsync();
        JsonNode.DeepEquals(JsonNode.Parse(actual), JsonNode.Parse(expectedJson)).Should()
            .BeTrue("the response was {0} and {1} was expected", actual, expectedJson);
    }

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
