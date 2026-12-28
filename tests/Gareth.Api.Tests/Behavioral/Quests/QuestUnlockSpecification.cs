using Gareth.Api.Tests.TestModels.Quests;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestUnlockSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long EpisodeId = 220010001;

    private readonly HttpClient _httpClient;

    public QuestUnlockSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        webApplicationFactory.MockSignedRequests();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest unlock should refuse, since no quest is unlocked with items")]
    public async Task Test1()
    {
        When("I try to unlock a quest");
        var response = await _httpClient.PostGameAsync(
            "/api/quest/unlock", new TestQuestEpisodeRequestViewModel { MasterQuestEpisodeId = EpisodeId, Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the unlock refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "EpisodeUnlockUnavailable",
            "This quest cannot be unlocked with items. No quest in the game data is unlocked this way.",
            $"Quest episode {EpisodeId} cannot be unlocked with items.");
    }
}
