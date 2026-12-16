using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartyMultiGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public PartyMultiGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Party multi gets should return no multiplayer parties, since multiplayer is not implemented")]
    public async Task Test1()
    {
        When("I get the multiplayer parties");
        var response = await _httpClient.PostGameAsync("/api/party/multi/gets", _request, Defaults.PlayerId);

        Then("I expect an empty multiplayer party list");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetRawText().Should().Be("""{"code":0,"multiParties":[]}""");
    }
}
