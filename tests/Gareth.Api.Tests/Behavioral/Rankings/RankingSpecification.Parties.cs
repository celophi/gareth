using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Rankings;

public partial class RankingSpecification
{
    [Fact(DisplayName = "Ranking party gets should send the episode's seven parties, three slots each, the first selected")]
    public async Task Test5()
    {
        When("I get the ranking parties");
        var response = await PostAsync("/api/party/ranking/gets");

        Then("I expect seven parties with three slots, the avatar leading the first");
        var parties = (await response.ReadGameJsonAsync()).GetProperty("rankingParties").EnumerateArray().ToList();
        parties.Should().HaveCount(7);
        parties.Should().OnlyContain(party => party.GetProperty("slots").GetArrayLength() == 3);
        parties.Select(party => party.GetProperty("isSelected").GetBoolean()).Should().Equal(true, false, false, false, false, false, false);
        parties[0].GetProperty("slots")[0].GetProperty("mainCharacterId").GetString().Should().Be("c00000001");
    }

    [Fact(DisplayName = "Ranking party gets should refuse an episode that has no ranked event")]
    public async Task Test6()
    {
        Given("an episode outside any ranked event");
        _request.MasterQuestEpisodeId = OtherEpisodeId;

        When("I get its ranking parties");
        var response = await PostAsync("/api/party/ranking/gets");

        Then("I expect no such parties");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PartyNotFound", "This party does not exist.", $"Episode {OtherEpisodeId} has no ranking parties.");
    }

    [Fact(DisplayName = "Ranking party sets should save the party, select it, and drop subs for a half-party event")]
    public async Task Test7()
    {
        Given("party 2 with a sub, selected");
        _request.RankingParties =
        [
            new TestRankingPartyRequestViewModel
            {
                MasterQuestEpisodeId = EpisodeId,
                PartyId = 2,
                Slots = [new TestPartySlotRequestViewModel { MainCharacterId = "c00000001", SubCharacterId = "c00000002" }, null],
                IsSelected = true,
            },
            null,
        ];

        When("I save it");
        var response = await PostAsync("/api/party/ranking/sets");

        Then("I expect party 2 selected, with its sub dropped, and saved");
        var parties = (await response.ReadGameJsonAsync()).GetProperty("rankingParties").EnumerateArray().ToList();
        parties.Single(party => party.GetProperty("isSelected").GetBoolean()).GetProperty("partyId").GetInt32().Should().Be(2);
        parties[1].GetProperty("slots")[0].GetProperty("subCharacterId").GetString().Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.RankingParties.Single(party => party.IsSelected).PartyId == 2)),
            Times.Once());
    }

    [Fact(DisplayName = "Ranking party recommend should fill the party with the player's characters")]
    public async Task Test8()
    {
        Given("party 1");
        _request.PartyId = 1;

        When("I ask for a recommended party");
        var response = await PostAsync("/api/party/ranking/recommend");

        Then("I expect party 1 of the episode, with three mains and no subs, since the event is a half party");
        var party = (await response.ReadGameJsonAsync()).GetProperty("rankingParty");
        party.GetProperty("masterQuestEpisodeId").GetInt64().Should().Be(EpisodeId);
        party.GetProperty("partyId").GetInt32().Should().Be(1);
        party.GetProperty("slots").EnumerateArray().Select(slot => slot.GetProperty("subCharacterId").GetString()).Should().Equal("", "", "");
        party.GetProperty("slots")[0].GetProperty("mainCharacterId").GetString().Should().NotBeEmpty();
    }
}
