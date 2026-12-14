using Gareth.Api.Ggl;

namespace Gareth.Api.Tests.Unit.Protocol;

public class OAuthHeaderTests
{
    [Fact(DisplayName = "OAuth header should return the requestor id")]
    public void Test1()
    {
        When("I read the requestor id of a signed request");
        var requestorId = OAuthHeader.RequestorId(Defaults.Authorization);

        Then("I expect the account uuid");
        requestorId.Should().Be("a1b2c3d4e5f60718293a4b5c6d7e8f90");
    }

    [Fact(DisplayName = "OAuth header should percent decode the parameters")]
    public void Test2()
    {
        When("I parse a header with percent encoded values");
        var parameters = OAuthHeader.Parse("OAuth oauth_signature=\"a%2Bb%3D\", oauth_nonce=\"n1\"");

        Then("I expect the decoded values");
        parameters.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["oauth_signature"] = "a+b=",
            ["oauth_nonce"] = "n1",
        });
    }

    [Theory(DisplayName = "OAuth header should return no requestor id when the header ")]
    [InlineData("is missing", null)]
    [InlineData("is empty", "")]
    [InlineData("uses another scheme", "Bearer xoauth_requestor_id=\"a1b2\"")]
    [InlineData("has no requestor id", "OAuth oauth_consumer_key=\"701804407732287\"")]
    public void Test3(string _, string? authorization)
    {
        When("I read the requestor id");
        var requestorId = OAuthHeader.RequestorId(authorization);

        Then("I expect none");
        requestorId.Should().BeNull();
    }
}
