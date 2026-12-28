using Gareth.Api.Tests.TestModels.Ggl;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglRefundBalanceSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public GglRefundBalanceSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Ggl refund balance should return a zero refund balance under entry when requested with ")]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Test1(string method)
    {
        When("I get the refund balance");
        var response = await _httpClient.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), "/v1.0/payment/refund/balance"),
            TestContext.Current.CancellationToken);

        Then("I expect the response to be ok with an empty refund");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestRefundBalanceEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new TestRefundBalanceEntryViewModel { BalanceChargeGem = 0, BalanceFreeGem = 0, BalanceTotalGem = 0, PaybackCode = string.Empty },
        });
    }
}
