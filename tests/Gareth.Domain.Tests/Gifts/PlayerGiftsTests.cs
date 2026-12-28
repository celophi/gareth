using Gareth.Domain.Gifts;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Gifts;

public class PlayerGiftsTests
{
    private const long TraderCharacterId = 600200001001;
    private const long TraderRewardGroupId = 420034000100;

    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    private long _characterLimit = 3;

    public PlayerGiftsTests()
    {
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf(It.IsAny<string>()))
            .Returns((string name) => name switch
            {
                "CHARACTER_MAX_POSSESSION_COUNT_DEFAULT" => _characterLimit,
                "MEMORY_GEM_MAX_POSSESSION_COUNT_DEFAULT" or "EQUIPMENT_MAX_POSSESSION_COUNT_DEFAULT" => 250,
                "MEMORY_GEM_MAX_POSSESSION_COUNT" or "EQUIPMENT_MAX_POSSESSION_COUNT" => 350,
                "MEMORY_GEM_EXTEND_POSSESSION_COUNT" or "EQUIPMENT_EXTEND_POSSESSION_COUNT" => 5,
                _ => 0,
            });
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 4, 3201000099));
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(TraderRewardGroupId))
            .Returns([new QuestRewardMasterInfo(415034010001, TraderRewardGroupId, (RewardType)3, TraderCharacterId, 1)]);
    }

    [Theory(DisplayName = "Player should extend the box of ")]
    [InlineData("memory gems", Player.MemoryGemExtendsType, 1, 0)]
    [InlineData("equipment", Player.EquipmentExtendsType, 0, 1)]
    public void Test1(string _, int extendsType, int expectedMemoryGems, int expectedEquipments)
    {
        When("the player extends the box, at no gem cost in this data");
        _player.ExtendPossession(extendsType, _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect one extension of that box only");
        _player.Extensions.Should().Be(new PossessionExtensions(0, expectedMemoryGems, expectedEquipments));
    }

    [Fact(DisplayName = "Player should send a traded character to the gift box when the character box is full")]
    public void Test2()
    {
        When("the player trades for two copies of a character with a full box");
        var outcome = _player.Exchange(
            new ExchangeItemMasterInfo(42030001001, ExchangeItemMasterInfo.PointConsumeType, 401010001, 0, TraderRewardGroupId, 0, 0, 0),
            2,
            _masterDataProviderMock.Object,
            Defaults.UtcNow);

        Then("I expect two gifts with their own ids and no character granted");
        outcome.GrantedCharacters.Should().BeEmpty();
        outcome.Gifts.Should().Equal(
            new GiftRecord("g00000001", RewardType.Character, TraderCharacterId, 1, 430000000001, Defaults.UtcNow),
            new GiftRecord("g00000002", RewardType.Character, TraderCharacterId, 1, 430000000001, Defaults.UtcNow));
        _player.Gifts.Should().HaveCount(2);
    }

    [Fact(DisplayName = "Player should keep every character when the game data sets no box limit")]
    public void Test3()
    {
        Given("no box limit in the game data");
        _characterLimit = 0;

        When("the player trades for a character");
        var outcome = _player.Exchange(
            new ExchangeItemMasterInfo(42030001001, ExchangeItemMasterInfo.PointConsumeType, 401010001, 0, TraderRewardGroupId, 0, 0, 0),
            1,
            _masterDataProviderMock.Object,
            Defaults.UtcNow);

        Then("I expect the character granted and no gift");
        outcome.GrantedCharacters.Should().ContainSingle();
        outcome.Gifts.Should().BeEmpty();
        _player.CharacterLimit(_masterDataProviderMock.Object).Should().Be(int.MaxValue);
    }

    [Fact(DisplayName = "Player should receive a character gift once the box has room, and receive a gift only once in one request")]
    public void Test4()
    {
        Given("a character gift sent while the box was full, and a box extended by five");
        _player.Exchange(
            new ExchangeItemMasterInfo(42030001001, ExchangeItemMasterInfo.PointConsumeType, 401010001, 0, TraderRewardGroupId, 0, 0, 0),
            1,
            _masterDataProviderMock.Object,
            Defaults.UtcNow);
        _characterLimit = 4;

        When("the player receives the gift, naming it twice");
        var receipt = _player.ReceiveGifts(["g00000001", "g00000001"], _masterDataProviderMock.Object, Defaults.UtcNow.AddHours(1));

        Then("I expect the character granted once and the gift received");
        receipt.Rewards.Characters.Should().ContainSingle(character => character.MasterCharacterId == TraderCharacterId);
        receipt.ReceivedGifts.Should().ContainSingle().Which.ReceivedAt.Should().Be(Defaults.UtcNow.AddHours(1));
        _player.Gifts.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player should take a received gift out of the box and never give its id to a later gift")]
    public void Test5()
    {
        Given("two character gifts sent while the box was full, the first received after an extension");
        _player.Exchange(TraderItem, 2, _masterDataProviderMock.Object, Defaults.UtcNow);
        _characterLimit = 4;
        _player.ReceiveGifts(["g00000001"], _masterDataProviderMock.Object, Defaults.UtcNow);

        When("the player trades for another character while the box is full again");
        var outcome = _player.Exchange(TraderItem, 1, _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the new gift to take the next id, and only the gifts still to receive in the box");
        outcome.Gifts.Should().ContainSingle().Which.GiftId.Should().Be("g00000003");
        _player.Gifts.Select(gift => gift.GiftId).Should().Equal("g00000002", "g00000003");
        _player.LastGiftNumber.Should().Be(3);
    }

    [Fact(DisplayName = "Player should not receive a gift that has run out, and should lose it from the box")]
    public void Test6()
    {
        Given("a player with one chest gift sent 30 days ago and one sent a day later");
        var player = TestPlayers.With(parts => parts with
        {
            GiftBox = new GiftBox(
                [ChestGift("g00000001", Defaults.UtcNow), ChestGift("g00000002", Defaults.UtcNow.AddDays(1))], PossessionExtensions.None, 2),
        });
        var now = Defaults.UtcNow.AddDays(30);

        When("the player collects both");
        var receipt = player.ReceiveGifts(["g00000001", "g00000002"], _masterDataProviderMock.Object, now);

        Then("I expect only the later one received, and nothing left in the box");
        receipt.ReceivedGifts.Select(gift => gift.GiftId).Should().Equal("g00000002");
        player.Gifts.Should().BeEmpty();
    }

    #region Helpers

    private static GiftRecord ChestGift(string giftId, DateTimeOffset sentAt) =>
        new(giftId, RewardType.Item, 1080002, 1, GiftReasons.TreasureChest, sentAt);

    private static ExchangeItemMasterInfo TraderItem =>
        new(42030001001, ExchangeItemMasterInfo.PointConsumeType, 401010001, 0, TraderRewardGroupId, 0, 0, 0);

    #endregion

    [Theory(DisplayName = "Player should get an operator's gift as ")]
    [InlineData("one gift of the whole amount, for crystals", RewardType.Gem, 0, 3000, new[] { 3000 })]
    [InlineData("a gift of one each, for allies", RewardType.Character, 600210302001, 3, new[] { 1, 1, 1 })]
    [InlineData("a gift of one each, for memory gems", RewardType.MemoryGem, 4001010003, 2, new[] { 1, 1 })]
    public void Test7(string _, RewardType rewardType, long itemId, int count, int[] expectedCounts)
    {
        Given("an ally and a memory gem that are out");
        _masterDataProviderMock.Setup(a => a.ObtainableCharacters).Returns([new ObtainableMasterInfo(600210302001, "Angela", 4, ReleaseWindow.Always)]);
        _masterDataProviderMock.Setup(a => a.ObtainableMemoryGems).Returns([new ObtainableMasterInfo(4001010003, "Cibba", 2, ReleaseWindow.Always)]);

        When("an operator sends the gift");
        _player.SendGift(new OperatorGift(rewardType, itemId, count, GiftReasons.ProductionTeam), _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect it in the gift box for thirty days, with the operator's reason");
        _player.Gifts.Select(gift => gift.ItemCount).Should().Equal(expectedCounts);
        _player.Gifts.Should().OnlyContain(gift =>
            gift.RewardType == rewardType
            && gift.ItemId == itemId
            && gift.MasterReasonId == 430000560000
            && gift.ExpiresAt == Defaults.UtcNow.AddDays(30));
    }

    [Theory(DisplayName = "Player should not get an operator's gift ")]
    [InlineData("of something the game does not have", RewardType.Character, 123, 1, GiftReasons.Reward, GameErrorType.GiftNotOffered)]
    [InlineData("of none", RewardType.Gem, 0, 0, GiftReasons.Reward, GameErrorType.GiftCountInvalid)]
    [InlineData("of more than one gift may hold", RewardType.Gem, 0, 1_000_001, GiftReasons.Reward, GameErrorType.GiftCountInvalid)]
    [InlineData("with a reason the game keeps for itself", RewardType.Gem, 0, 1, GiftReasons.Ranking, GameErrorType.GiftReasonInvalid)]
    public void Test8(string _, RewardType rewardType, long itemId, int count, long reasonId, GameErrorType expectedError)
    {
        When("an operator sends it");
        var send = () => _player.SendGift(new OperatorGift(rewardType, itemId, count, reasonId), _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect it refused, and nothing in the gift box");
        send.Should().Throw<GameException>().Which.ErrorType.Should().Be(expectedError);
        _player.Gifts.Should().BeEmpty();
    }
}
