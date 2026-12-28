using Gareth.Api.Tests.TestModels.Quests;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestEpisodeTicketChargeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long EpisodeId = 220010001;

    private readonly HttpClient _httpClient;

    public QuestEpisodeTicketChargeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        webApplicationFactory.MockSignedRequests();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest episode ticket charge should refuse, since no quest sells tries")]
    public async Task Test1()
    {
        When("I try to buy more tries for a quest");
        var response = await _httpClient.PostGameAsync(
            "/api/quest/episodeticket/charge", new TestQuestEpisodeRequestViewModel { MasterQuestEpisodeId = EpisodeId, Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the purchase refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "EpisodeTriesNotForSale",
            "Tries for this quest cannot be bought. No quest in the game data sells them.",
            $"Tries for quest episode {EpisodeId} cannot be bought.");
    }
}
