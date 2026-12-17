using Gareth.Api.Ggl;
using Gareth.Api.Protocol;
using Gareth.Domain.Identity;
using Microsoft.AspNetCore.Http;

namespace Gareth.Api.Tests.Unit.Protocol;

public class RequestSignatureTests
{
    private const string GameSignature =
        "q3d3vUHPNOZs3t+gggkfCfrkx+3MuFoPyp/a9AZqwXAQ40xSBrVjzOO92yf0MM4nybwmrRKUMCJNltBIYYxXfg==";

    private const string GglSignature =
        "dUXJYErVKDS+CmVjFPzZ6C2sWzsS3wQ4mdt8V6rNnsjOgV/yvBBPNo4fD1sHQlqfE1dd7tME/6w5LNGJuDMHXg==";

    private static readonly DevicePublicKey PublicKey = DevicePublicKey.Parse(Defaults.DevicePublicKey);

    [Fact(DisplayName = "A game request should match a signature OpenSSL made with a 512 bit key, the size the client uses")]
    public void Test1()
    {
        Given("the headers and body of a game request");
        var headers = new HeaderDictionary
        {
            ["x-player-id"] = "1000001",
            ["x-client-version"] = "1.13.1",
            ["x-asset-version"] = "1fd45abed3086babd285ed7dc74a1f26",
            ["x-client-timestamp"] = "1797154200",
            ["x-msgid"] = "1797154201",
        };

        When("I build the content the client signs");
        var content = GameRequestSignature.ContentOf(headers, "golden body"u8.ToArray());

        Then("I expect the signature to match");
        PublicKey.Verifies(content, GameSignature).Should().BeTrue();
    }

    [Fact(DisplayName = "A GGL request should match a signature OpenSSL made, with its query among the OAuth parameters")]
    public void Test2()
    {
        Given("the OAuth parameters of a GGL request to a slash padded address");
        var parameters = new Dictionary<string, string>
        {
            ["xoauth_requestor_id"] = Defaults.Uuid,
            ["timestamp"] = "1797150000",
            ["oauth_version"] = "1.0",
            ["oauth_timestamp"] = "1797154200",
            ["oauth_signature_method"] = "RSA-SHA1",
            ["oauth_signature"] = GglSignature,
            ["oauth_nonce"] = "-2771374625368854428",
            ["oauth_consumer_key"] = Defaults.AppId,
            ["oauth_body_hash"] = "2jmj7l5rSw0yVb/vlWAYkK/YBwk=",
        };

        When("I build the content the client signs");
        var content = GglRequestSignature.ContentOf(
            "POST", "http://127.0.0.1:8900/////////////////v1.0/auth/authorize", parameters);

        Then("I expect the signature to match");
        PublicKey.Verifies(content, GglSignature).Should().BeTrue();
    }

    [Fact(DisplayName = "A signature should have the same content hash however its base64 is written, so that a repeated request is recognised")]
    public void Test3()
    {
        Given("a signature and the same one with a space in its base64");
        var signature = new RequestSignature(GameSignature, [[1, 2, 3]]);
        var respaced = new RequestSignature(GameSignature.Insert(4, " "), [[1, 2, 3]]);

        When("I hash the content of both");
        var hashes = new[] { signature.ContentHash(), respaced.ContentHash() };

        Then("I expect the same hash");
        hashes.Distinct().Should().ContainSingle();
    }
}
