using System.Text;
using Gareth.Api.Protocol;

namespace Gareth.Api.Tests.Unit.Protocol;

public class GameBodyCodecTests
{
    private static readonly byte[] PlainJson = Encoding.UTF8.GetBytes("{\"code\":0}");
    private static readonly byte[] WireBytes = Convert.FromHexString("b6e61e69f41f5a3461f6");

    [Fact(DisplayName = "Game body codec should encode bytes exactly as the reference server does")]
    public void Test1()
    {
        When("I encode a json body");
        var wire = GameBodyCodec.Encode(PlainJson);

        Then("I expect the bytes the python reference server produces");
        wire.Should().Equal(WireBytes);
    }

    [Fact(DisplayName = "Game body codec should decode the reference server's bytes back to the json body")]
    public void Test2()
    {
        When("I decode the reference server's bytes");
        var plain = GameBodyCodec.Decode(WireBytes);

        Then("I expect the original json body");
        plain.Should().Equal(PlainJson);
    }

    [Fact(DisplayName = "Game body codec should not be its own inverse because of the ciphertext feedback")]
    public void Test3()
    {
        When("I encode the encoded bytes again");
        var twice = GameBodyCodec.Encode(GameBodyCodec.Encode(PlainJson));

        Then("I expect something other than the original body");
        twice.Should().NotEqual(PlainJson);
    }

    [Fact(DisplayName = "Game body codec should unpack what it packs")]
    public void Test4()
    {
        Given("a packed body");
        var json = Encoding.UTF8.GetBytes("{\"code\":0,\"userStatus\":{\"name\":\"Quilta\"}}");
        var wire = GameBodyCodec.Pack(json);

        When("I unpack it");
        var unpacked = GameBodyCodec.Unpack(wire);

        Then("I expect the original json");
        unpacked.Should().Equal(json);
    }

    [Fact(DisplayName = "Game body codec should gzip before encoding so the decoded bytes start with the gzip magic")]
    public void Test5()
    {
        When("I pack a body");
        var wire = GameBodyCodec.Pack(PlainJson);

        Then("I expect the decoded bytes to be gzip");
        GameBodyCodec.Decode(wire)[..2].Should().Equal(0x1F, 0x8B);
    }

    [Fact(DisplayName = "Game body codec should throw when the wire bytes are not a packed body")]
    public void Test6()
    {
        When("I unpack bytes that were never packed");
        var unpack = () => GameBodyCodec.Unpack(PlainJson);

        Then("I expect invalid data");
        unpack.Should().Throw<InvalidDataException>();
    }
}
