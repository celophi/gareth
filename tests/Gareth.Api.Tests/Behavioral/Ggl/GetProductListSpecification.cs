namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GetProductListSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public GetProductListSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Get product list should return an empty list when requested with ")]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Test1(string method)
    {
        When("I get the products available to buy");
        var response = await _httpClient.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), "/v1.0/payment/productlist"),
            TestContext.Current.CancellationToken);

        Then("I expect the response to be ok with no purchasable products");
        await response.ShouldBeOkWithJsonAsync(
            """{"result":"OK","code":0,"message":"","entry":{"products":[],"welcome":0}}""");
    }
}
