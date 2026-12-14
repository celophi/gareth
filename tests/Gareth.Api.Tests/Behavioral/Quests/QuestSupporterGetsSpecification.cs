using System.Text.Json;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestSupporterGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public QuestSupporterGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest supporter gets should return no supporters, since friends are not implemented")]
    public async Task Test1()
    {
        When("I get the quest supporters");
        var response = await _httpClient.PostGameAsync("/api/quest/supporter/gets", _request, Defaults.PlayerId);

        Then("I expect an empty supporter list");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetRawText().Should().Be("""{"code":0,"supporters":[]}""");
    }
}
