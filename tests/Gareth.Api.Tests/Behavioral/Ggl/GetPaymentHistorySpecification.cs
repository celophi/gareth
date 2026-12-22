namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GetPaymentHistorySpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public GetPaymentHistorySpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Get payment history should return an empty page with the requested pagination")]
    [InlineData(0, 20)]
    [InlineData(40, 10)]
    public async Task Test1(int offset, int limit)
    {
        When("I get a page of the payment history");
        var response = await _httpClient.GetAsync(
            $"/v1.0/payment/history?offset={offset}&limit={limit}",
            TestContext.Current.CancellationToken);

        Then("I expect the response to be ok with no transactions and no next page");
        await response.ShouldBeOkWithJsonAsync(
            $$$"""{"result":"OK","code":0,"message":"","entry":{"offset":{{{offset}}},"limit":{{{limit}}},"has_next":false,"transactions":[]}}""");
    }

    [Theory(DisplayName = "Get payment history should refuse invalid pagination")]
    [InlineData("?offset=-1&limit=20")]
    [InlineData("?offset=abc&limit=20")]
    [InlineData("?offset=0&limit=0")]
    [InlineData("?offset=0&limit=-1")]
    public async Task Test2(string query)
    {
        When("I get the payment history with invalid pagination");
        var response = await _httpClient.GetAsync($"/v1.0/payment/history{query}", TestContext.Current.CancellationToken);

        Then("I expect the request to be refused");
        response.ShouldHaveStatusCode(System.Net.HttpStatusCode.BadRequest);
    }
}
