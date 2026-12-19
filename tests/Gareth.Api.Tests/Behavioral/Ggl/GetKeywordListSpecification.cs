namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GetKeywordListSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<TimeProvider> _timeProviderMock;

    public GetKeywordListSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _timeProviderMock = webApplicationFactory.Mock<TimeProvider>();
        _timeProviderMock
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Get keyword list should return one placeholder keyword so that the client can filter names")]
    public async Task Test1()
    {
        When("I get the keyword list");
        var response = await _httpClient.GetAsync("/v1.0/moderate/keywordlist", TestContext.Current.CancellationToken);

        Then("I expect the response to be ok with the following keyword list");
        await response.ShouldBeOkWithResponseAsync(new TestGglKeywordListResponseViewModel
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new TestKeywordListEntryViewModel
            {
                Timestamp = "1797154200",
                Keywords =
                [
                    new TestKeywordViewModel { Id = 1, Type = 0, Rank = 1, Keyword = "⁣eom-local-placeholder⁣" },
                ],
            },
        });
    }
}
