using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Characters;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Users;

public partial class UserGetsSpecification
{
    private const long PreRegistrationReasonId = 430000510002;
    private const long PrimmId = 600210202002;

    [Fact(DisplayName = "User gets should send the launch bonuses to the gift box as pre-registration rewards, and leave the inventory alone")]
    public async Task Test25()
    {
        Given("the launch bonuses in the game data, and a player who has not had them");
        SetUpLaunchBonuses();

        When("I sign in");
        var response = await GetUserAsync();

        Then("I expect a gift for each of the eight");
        _player!.Gifts.Select(gift => (gift.RewardType, gift.ItemId, gift.ItemCount)).Should().Equal(
            ((int)RewardType.Gem, 0, 800),
            ((int)RewardType.Gem, 0, 900),
            ((int)RewardType.Character, PrimmId, 1),
            ((int)RewardType.Gem, 0, 1000),
            ((int)RewardType.MemoryGem, 4001111009, 1),
            ((int)RewardType.Character, 600270001004, 1),
            ((int)RewardType.Character, 600270019004, 1),
            ((int)RewardType.Item, 1070001, 100));
        _player.Gifts.Should().OnlyContain(gift => gift.MasterReasonId == PreRegistrationReasonId);

        Then("I expect the same three allies as before, because the tutorial picks allies by their place in the list");
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.Characters.Select(character => character.CharacterId).Should().Equal(
            StarterRoster.AvatarCharacterId, StarterRoster.CompanionCharacterId, StarterRoster.SecondCompanionCharacterId);
        _player.Gems.Should().Be(0);
    }

    [Fact(DisplayName = "User gets should send the launch bonuses once, however often the player signs in")]
    public async Task Test26()
    {
        Given("a player who got the launch bonuses at an earlier sign-in");
        SetUpLaunchBonuses();
        await GetUserAsync();

        When("I sign in again");
        await GetUserAsync();

        Then("I expect eight gifts and no second save");
        _player!.Gifts.Should().HaveCount(8);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "User gets should send Primm to a player who already has her, as the original did")]
    public async Task Test27()
    {
        Given("a player with a six star Primm");
        SetUpLaunchBonuses();
        var primm = new CharacterDataModel { CharacterId = "c00000003", MasterCharacterId = PrimmId, Rarity = 6, Level = 60 };
        _player = _player! with { Characters = [primm], CharacterSequence = 3 };

        When("I sign in");
        await GetUserAsync();

        Then("I expect another Primm in the gift box, and the first one unchanged");
        _player.Gifts.Should().ContainSingle(gift => gift.ItemId == PrimmId);
        _player.Characters.Should().ContainSingle().Which.Should().Match<CharacterDataModel>(character => character.Rarity == 6 && character.Level == 60);
    }

    [Fact(DisplayName = "User gets should send the launch bonuses once when two sign-ins race")]
    public async Task Test28()
    {
        Given("another sign-in that saves the launch bonuses first");
        SetUpLaunchBonuses();
        _gameDatabaseProviderMock.Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback<PlayerDataModel>(saved => _player = saved with { Version = saved.Version + 1 })
            .ReturnsAsync(DocumentSave.Conflict);

        When("I sign in while that save happens");
        await GetUserAsync();

        Then("I expect eight gifts and no second attempt to save");
        _player!.Gifts.Should().HaveCount(8);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "User gets should hold all the launch bonuses back while the game data misses one, and send them once it is there")]
    public async Task Test29()
    {
        Given("game data without the last launch bonus, and a sign-in that sent nothing");
        var lastGroupId = Player.LaunchBonusRewardGroupIds[^1];
        SetUpLaunchBonuses();
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(lastGroupId)).Returns([]);
        await GetUserAsync();
        _player!.Gifts.Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());

        When("I sign in after the data is complete");
        SetUpLaunchBonuses();
        await GetUserAsync();

        Then("I expect all eight gifts");
        _player.Gifts.Should().HaveCount(8);
    }

    private void SetUpLaunchBonuses()
    {
        Reward[] rewards =
        [
            new(RewardType.Gem, 0, 800),
            new(RewardType.Gem, 0, 900),
            new(RewardType.Character, PrimmId, 1),
            new(RewardType.Gem, 0, 1000),
            new(RewardType.MemoryGem, 4001111009, 1),
            new(RewardType.Character, 600270001004, 1),
            new(RewardType.Character, 600270019004, 1),
            new(RewardType.Item, 1070001, 100),
        ];
        foreach (var (groupId, reward) in Player.LaunchBonusRewardGroupIds.Zip(rewards))
        {
            _masterDataProviderMock.Setup(a => a.QuestRewardsOf(groupId))
                .Returns([new QuestRewardMasterInfo(groupId, groupId, reward.Type, reward.ItemId, reward.Quantity, IsGift: true)]);
        }

        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved with { Version = saved.Version + 1 });
    }
}
