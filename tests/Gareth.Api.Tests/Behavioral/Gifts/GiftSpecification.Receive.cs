using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Gifts;

public partial class GiftSpecification
{
    [Fact(DisplayName = "Gift receive should give the character and the tickets of the gifts, and mark them received")]
    public async Task Test3()
    {
        When("I receive both gifts while the box has room for one more character");
        var response = await _httpClient.PostGameAsync("/api/gift/receive", _receiveRequest, Defaults.PlayerId);

        Then("I expect both gifts received now, the character granted and the tickets kept");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("gifts").EnumerateArray().Should().OnlyContain(gift =>
            gift.GetProperty("isReceived").GetBoolean() && gift.GetProperty("receivedAt").GetInt64() == Defaults.UtcNowUnixSeconds);
        var reward = body.GetProperty("reward");
        reward.GetProperty("characters").EnumerateArray().Single().GetProperty("masterCharacterId").GetInt64().Should().Be(GiftedMasterCharacterId);
        reward.GetProperty("items").GetRawText().Should().Be($$"""[{"masterItemId":{{TicketId}},"quantity":2}]""");
        reward.GetProperty("weapons").EnumerateArray().Should().Contain(weapon => weapon.GetProperty("masterWeaponId").GetInt64() == GiftedWeaponId);
        body.ShouldContainNoNulls();

        Then("I expect the player saved with the character, the tickets and every gift received");
        _player!.Characters.Should().ContainSingle(character => character.MasterCharacterId == GiftedMasterCharacterId);
        _player.Items.Should().ContainSingle(item => item.MasterId == TicketId && item.Quantity == 2);
        _player.Gifts.Should().OnlyContain(gift => gift.ReceivedAt != null);
    }

    [Fact(DisplayName = "Gift receive should keep a character gift in the box while the character box is full")]
    public async Task Test4()
    {
        Given("a character box that holds only the three starters");
        _characterLimit = 3;

        When("I receive both gifts");
        var response = await _httpClient.PostGameAsync("/api/gift/receive", _receiveRequest, Defaults.PlayerId);

        Then("I expect only the tickets received, and the character gift still waiting");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("gifts").EnumerateArray().Select(gift => gift.GetProperty("giftId").GetString()).Should().Equal("g00000002");
        _player!.Gifts.Single(gift => gift.GiftId == "g00000001").ReceivedAt.Should().BeNull();
    }

    [Theory(DisplayName = "Gift receive should refuse a gift the player cannot receive, for ")]
    [InlineData("an unknown gift", "g00000009")]
    [InlineData("a gift already received", "g00000003")]
    public async Task Test5(string _, string giftId)
    {
        Given("a request for that gift");
        _receiveRequest.GiftIds = [giftId];

        When("I receive it");
        var response = await _httpClient.PostGameAsync("/api/gift/receive", _receiveRequest, Defaults.PlayerId);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "GiftNotFound", "This gift cannot be received.", $"The player has no gift {giftId} to receive.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Gift receive should keep memory gem gifts in the box once the gem box is full")]
    public async Task Test10()
    {
        Given("two memory gem gifts and a gem box with room for one gem");
        _memoryGemLimit = 1;
        _player = _player! with
        {
            Gifts =
            [
                new GiftDataModel { GiftId = "g00000004", RewardType = 4, ItemId = 4001110001, ItemCount = 1, RegisteredAt = Defaults.UtcNowUnixSeconds - 60 },
                new GiftDataModel { GiftId = "g00000005", RewardType = 4, ItemId = 4001000001, ItemCount = 1, RegisteredAt = Defaults.UtcNowUnixSeconds - 60 },
            ],
        };
        _receiveRequest.GiftIds = ["g00000004", "g00000005"];

        When("I receive both gifts");
        var response = await _httpClient.PostGameAsync("/api/gift/receive", _receiveRequest, Defaults.PlayerId);

        Then("I expect the first gift received with its gem, and the second still waiting");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("gifts").EnumerateArray().Select(gift => gift.GetProperty("giftId").GetString()).Should().Equal("g00000004");
        body.GetProperty("reward").GetProperty("memoryGems").EnumerateArray().Single().GetProperty("masterMemoryGemId").GetInt64().Should().Be(4001110001);
        _player!.MemoryGems.Should().ContainSingle();
        _player.Gifts.Single(gift => gift.GiftId == "g00000005").ReceivedAt.Should().BeNull();
    }
}
