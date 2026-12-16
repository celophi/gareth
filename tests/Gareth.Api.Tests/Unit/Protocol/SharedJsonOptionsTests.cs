using System.Text.Json;
using Gareth.Api.Ggl;
using Gareth.Api.Protocol;

namespace Gareth.Api.Tests.Unit.Protocol;

public class SharedJsonOptionsTests
{
    public static TheoryData<string, JsonSerializerOptions> SharedOptions => new()
    {
        { nameof(GameJson), GameJson.Options },
        { nameof(GglJson), GglJson.Options },
    };

    [Theory(DisplayName = "Shared json options should be read-only with a resolver before the first request when they are ")]
    [MemberData(nameof(SharedOptions))]
    public void Test1(string _, JsonSerializerOptions options)
    {
        When("I look at the options before anything serializes with them");
        var isReadOnly = options.IsReadOnly;

        Then("I expect them to be read-only, so TypedResults.Json never sets a resolver on them while another request serializes");
        isReadOnly.Should().BeTrue();
        options.TypeInfoResolver.Should().NotBeNull();
    }
}
