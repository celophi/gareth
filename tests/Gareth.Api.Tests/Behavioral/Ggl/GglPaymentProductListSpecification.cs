using Gareth.Api.Tests.TestModels.Ggl;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglPaymentProductListSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public GglPaymentProductListSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Ggl payment product list should return an empty list when requested with ")]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Test1(string method)
    {
        When("I get the products available to buy");
        var response = await _httpClient.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), "/v1.0/payment/productlist"),
            TestContext.Current.CancellationToken);

        Then("I expect the response to be ok with no purchasable products");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestProductListEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new TestProductListEntryViewModel { Products = [], Welcome = 0 },
        });
    }
}
