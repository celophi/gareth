using System.Text.Json;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.LoginBonuses;

public class LoginBonusReceiveSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private readonly TestDummyParameterRequestViewModel _request = new()
    {
        DummyParameter = 0,
        Hdr = Defaults.Hdr,
    };

    public LoginBonusReceiveSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);

        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _timeProviderMock = webApplicationFactory.Mock<TimeProvider>();
        _timeProviderMock
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Login bonus receive should return no login bonuses and an empty reward, since login bonuses are not implemented")]
    public async Task Test1()
    {
        When("I receive the login bonus");
        var response = await _httpClient.PostGameAsync("/api/loginbonus/receive", _request, Defaults.PlayerId);

        Then("I expect no updated login bonuses");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("updatedLoginBonuses").GetArrayLength().Should().Be(0);

        Then("I expect a reward whose every list is an empty array");
        body.GetProperty("reward").EnumerateObject().Should().OnlyContain(field =>
            field.Value.ValueKind == JsonValueKind.Array && field.Value.GetArrayLength() == 0);
        body.ShouldContainNoNulls();
    }
}
