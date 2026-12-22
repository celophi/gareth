using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Patching;

public class ServerAddressTests
{
    [Theory(DisplayName = "Server address should keep only the scheme, host and port when it is ")]
    [InlineData("an http address with a port", "http://203.0.113.7:8899", "http://203.0.113.7:8899")]
    [InlineData("an https address with a host name", "https://play.example.net", "https://play.example.net")]
    [InlineData("an address with a trailing slash", "http://127.0.0.1:8899/", "http://127.0.0.1:8899")]
    [InlineData("34 characters long", "http://abcdefghijklmnop.example:81", "http://abcdefghijklmnop.example:81")]
    public void Test1(string _, string value, string expected)
    {
        When("I parse the address");
        var address = ServerAddress.Parse(value);

        Then("I expect the base address");
        address.BaseUrl.Should().Be(expected);
    }

    [Theory(DisplayName = "Server address should refuse an address when it ")]
    [InlineData("is not a URL", "127.0.0.1:8899", "must be an http:// or https:// address")]
    [InlineData("uses another scheme", "ftp://example.net", "must be an http:// or https:// address")]
    [InlineData("has a path", "http://example.net/game", "must be only a scheme, a host and a port")]
    [InlineData("has a query", "http://example.net/?a=1", "must be only a scheme, a host and a port")]
    [InlineData("is longer than 34 characters", "http://abcdefghijklmnopq.example:81", "It must fit in the shortest address it replaces: 34 characters.")]
    [InlineData("is an https address with a host name over 26 characters", "https://abcdefghijklmnopq.example.net", "With https:// and no port, that leaves 26 for the host name.")]
    public void Test2(string _, string value, string expectedMessage)
    {
        When("I parse the address");
        var parse = () => ServerAddress.Parse(value);

        Then("I expect an error that says why");
        parse.Should().Throw<OperatorException>().Which.Message.Should().Contain(expectedMessage);
    }

    [Theory(DisplayName = "Server address should say whether it is https when it is ")]
    [InlineData("an http address", "http://203.0.113.7:8899", false)]
    [InlineData("an https address", "https://play.example.net", true)]
    [InlineData("an https address in capitals", "HTTPS://play.example.net", true)]
    public void Test3(string _, string value, bool expected)
    {
        When("I parse the address");
        var address = ServerAddress.Parse(value);

        Then("I expect it to say whether it is https");
        address.IsHttps.Should().Be(expected);
    }
}
