using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public partial class QuestFinishSpecification
{
    [Fact(DisplayName = "Quest finish should give the unit exp to every character of the party, level them up and send them in the reward")]
    public async Task Test28()
    {
        Given("a party of the three starters");
        _player = _player! with
        {
            Parties =
            [
                new PartyDataModel
                {
                    PartyId = 1,
                    Slots =
                    [
                        new PartySlotDataModel { MainCharacterId = "c00000001", SubCharacterId = "c00000002" },
                        new PartySlotDataModel { MainCharacterId = "c00000000" },
                    ],
                },
            ],
        };

        When("I clear the quest worth 50 unit exp");
        var response = await FinishQuestAsync();

        Then("I expect each starter at level 4 with 50 exp, in the reward and among the party characters");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        var characters = body.Reward.Characters.ToList();
        characters.Select(character => character.CharacterId).Should().BeEquivalentTo("c00000000", "c00000001", "c00000002");
        characters.Should().OnlyContain(character => character.Level == 4 && character.Exp == 50);
        body.PartyCharacters
            .Where(character => character.CharacterId != string.Empty)
            .Should().OnlyContain(character => character.Level == 4);

        Then("I expect the starters' growth saved");
        Saved().StarterCharacters.Should().HaveCount(3).And.OnlyContain(starter => starter.Level == 4 && starter.Exp == 50);
    }

    [Fact(DisplayName = "Quest finish should give no exp, and send the party unchanged, when the game asks it to ignore exp")]
    public async Task Test29()
    {
        Given("a finish that ignores exp");
        _request.IsIgnoreExp = true;

        When("I clear the quest");
        var response = await FinishQuestAsync();

        Then("I expect no unit exp, and the party sent unchanged so the results screen shows its levels");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.UnitExp.Should().Be(0);
        var character = body.Reward.Characters.Single();
        character.Level.Should().Be(1);
        character.Exp.Should().Be(0);
        Saved().StarterCharacters.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should stop a character's exp at its rarity's level cap")]
    public async Task Test30()
    {
        Given("a level cap of 3 for one-star characters");
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf("character.max_level_rarity_1"))
            .Returns(3);

        When("I clear the quest worth 50 unit exp");
        await FinishQuestAsync();

        Then("I expect the one-star avatar at level 3 with the 25 exp that level needs");
        Saved().StarterCharacters.Single(starter => starter.CharacterId == "c00000001")
            .Should().Match<CharacterDataModel>(starter => starter.Level == 3 && starter.Exp == 25);
    }

    [Fact(DisplayName = "Quest finish should grow a drawn character in the party and keep its growth on the character")]
    public async Task Test31()
    {
        Given("a party led by a drawn character with 40 exp at level 3");
        _player = _player! with
        {
            Characters = [new CharacterDataModel { CharacterId = "c00000003", MasterCharacterId = 600200001001, Rarity = 4, Level = 3, Exp = 40 }],
            Parties = [new PartyDataModel { PartyId = 1, Slots = [new PartySlotDataModel { MainCharacterId = "c00000003" }] }],
        };

        When("I clear the quest worth 50 unit exp");
        await FinishQuestAsync();

        Then("I expect the character at level 5 with 90 exp, and no starter grown");
        Saved().Characters.Single().Should().Match<CharacterDataModel>(character => character.Level == 5 && character.Exp == 90);
        Saved().StarterCharacters.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should add the user exp to the player's rank and save it")]
    public async Task Test32()
    {
        Given("a player at rank 2 with 3 exp, and a level 5 that needs 200");
        _player = _player! with { RankExp = 3, RankLevel = 2 };
        _masterDataProviderMock.Setup(a => a.UserLevelExp).Returns([0, 3, 6, 10, 200]);

        When("I clear the quest worth 100 user exp");
        var response = await FinishQuestAsync();

        Then("I expect rank 4 with 103 exp, sent and saved");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        var rank = body.UserStatus.UserRank;
        rank.Exp.Should().Be(103);
        rank.Level.Should().Be(4);
        Saved().Should().Match<PlayerDataModel>(player => player.RankExp == 103 && player.RankLevel == 4);
    }

    [Fact(DisplayName = "Quest finish should keep the rank when the quest is lost")]
    public async Task Test33()
    {
        Given("a player at rank 2 with 3 exp");
        _player = _player! with { RankExp = 3, RankLevel = 2 };
        _request.IsCleared = false;

        When("I lose the quest");
        var response = await FinishQuestAsync();

        Then("I expect rank 2 with 3 exp");
        var rank = (await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>()).UserStatus.UserRank;
        rank.Exp.Should().Be(3);
        rank.Level.Should().Be(2);
    }

    [Fact(DisplayName = "Quest finish should send the party unchanged when the quest is lost, so the results screen shows its levels")]
    public async Task Test45()
    {
        Given("a lost quest");
        _request.IsCleared = false;

        When("I finish it");
        var response = await FinishQuestAsync();

        Then("I expect the party's character at its own level and exp, with no exp given");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.UnitExp.Should().Be(0);
        var character = body.Reward.Characters.Single();
        character.Level.Should().Be(1);
        character.Exp.Should().Be(0);
    }

    [Fact(DisplayName = "Quest finish should send the link and weapon levels a win raised, mark the member whose link level rose, and send the weapon exp")]
    public async Task Test56()
    {
        Given("game data where the avatar's identity reaches link level 2 at 1 exp and the lance level 2 at 1 exp");
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 1, 0, MasterIdentityId: 600100011101));
        _masterDataProviderMock
            .Setup(a => a.LinkLevelsOf(600100011101))
            .Returns([new(600100011101, 1, 0, 0), new(600100011101, 2, 1, 0)]);
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(It.IsAny<long>())).Returns(8);
        _masterDataProviderMock.Setup(a => a.WeaponLevelsOf(8)).Returns([new(8, 1, 0), new(8, 2, 1)]);

        When("I clear the quest with the starter party, the avatar alone");
        var response = await FinishQuestAsync();

        Then("I expect the new link and lance levels in the reward, the avatar marked, and one weapon exp");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.LinkLevels.Should().Equal(
            new TestLinkLevelViewModel { MasterIdentityId = 600100011101, Exp = 1, Level = 2, ReceivedLevel = 0, IsConfirmed = false });
        body.Reward.WeaponLevels.Should().Equal(new TestWeaponLevelViewModel { WeaponType = 8, Exp = 1, Level = 2 });
        body.WeaponExp.Should().Be(1);
        body.PartyCharacters
            .Single(character => character.CharacterId == "c00000001")
            .IsLinkLevelUp.Should().BeTrue();

        Then("I expect both saved");
        Saved().LinkLevels.Should().ContainSingle().Which.Level.Should().Be(2);
        Saved().WeaponLevels.Should().ContainSingle().Which.Level.Should().Be(2);
    }
}
