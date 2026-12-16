using System.Text;
using Gareth.Api.Protocol;

namespace Gareth.Api.Tests.Unit.Protocol;

public class MaintenanceCodecTests
{
    private static readonly byte[] PlainJson = Encoding.UTF8.GetBytes("{\"enabled\":0}");

    [Fact(DisplayName = "Maintenance codec should apply the keystream exactly as the reference server does")]
    public void Test1()
    {
        When("I apply the keystream to a notice");
        var encoded = MaintenanceCodec.Apply(PlainJson);

        Then("I expect the bytes the python reference server produces");
        encoded.Should().Equal(Convert.FromHexString("7a144ad28c70d7dd7d0cbdc4f8"));
    }

    [Fact(DisplayName = "Maintenance codec should be its own inverse")]
    public void Test2()
    {
        When("I apply the keystream twice");
        var twice = MaintenanceCodec.Apply(MaintenanceCodec.Apply(PlainJson));

        Then("I expect the original notice");
        twice.Should().Equal(PlainJson);
    }
}
