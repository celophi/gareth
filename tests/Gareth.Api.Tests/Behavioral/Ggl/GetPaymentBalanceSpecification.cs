namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GetPaymentBalanceSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public GetPaymentBalanceSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Get payment balance should return a zero gem balance under entry")]
    public async Task Test1()
    {
        When("I get the payment balance");
        var response = await _httpClient.GetAsync("/v1.0/payment/balance", TestContext.Current.CancellationToken);

        Then("I expect the response to be ok with the following balance");
        await response.ShouldBeOkWithResponseAsync(new TestGglBalanceResponseViewModel
        {
            Result = "OK",
            Code = 0,
            Message = "",
            Entry = new TestBalanceEntryViewModel { BalanceChargeGem = 0, BalanceFreeGem = 0, BalanceTotalGem = 0 },
        });
    }
}
