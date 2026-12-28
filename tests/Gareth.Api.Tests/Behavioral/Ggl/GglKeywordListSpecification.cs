using Gareth.Api.Tests.TestModels.Ggl;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglKeywordListSpecification
    : IClassFixture<WebApplicationFactoryFixture>, IClassFixture<BlockedWordsWebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly HttpClient _blockingHttpClient;

    public GglKeywordListSpecification(
        WebApplicationFactoryFixture webApplicationFactory, BlockedWordsWebApplicationFactoryFixture blockingWebApplicationFactory)
    {
        webApplicationFactory.Mock<TimeProvider>()
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);
        blockingWebApplicationFactory.Mock<TimeProvider>()
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
        _blockingHttpClient = blockingWebApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Ggl keyword list should return one placeholder keyword so that the client can filter names")]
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

    [Fact(DisplayName = "Ggl keyword list should add the operator's blocked words, lowercased and once each, as words the game refuses")]
    public async Task Test2()
    {
        When($"I get the keyword list with the blocked words \"{BlockedWordsWebApplicationFactoryFixture.BlockedWords}\"");
        var response = await _blockingHttpClient.GetAsync("/v1.0/moderate/keywordlist", TestContext.Current.CancellationToken);

        Then("I expect the placeholder, then each blocked word as a substring with the black rank");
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
                    new TestKeywordViewModel { Id = 1, Type = 0, Rank = 1, Keyword = "\u2063eom-local-placeholder\u2063" },
                    new TestKeywordViewModel { Id = 2, Type = 0, Rank = 0, Keyword = "rabite" },
                    new TestKeywordViewModel { Id = 3, Type = 0, Rank = 0, Keyword = "darklord" },
                ],
            },
        });
    }
}
