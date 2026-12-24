using Gareth.Domain.Characters;
using Gareth.Domain.Parties;

namespace Gareth.Domain.Tests.Coop;

public class PlayerCoopTests
{
    [Fact(DisplayName = "Player co-op host card should show the avatar at level one when the multi party has no one else")]
    public void Test1()
    {
        Given("a new player with the starter multi party");
        var player = TestPlayers.With();

        When("I make their host card");
        var card = player.CoopCard();

        Then("I expect the avatar from the starter roster, as the player's number");
        card.Number.Should().Be(player.Number);
        card.MasterCharacterId.Should().Be(player.AllCharacters().Single(character => character.CharacterId == StarterRoster.AvatarCharacterId).MasterCharacterId);
        card.Level.Should().Be(player.Rank.Level);
    }

    [Fact(DisplayName = "Player co-op host card should fall back to the favorite character when the multi party's leader is gone")]
    public void Test2()
    {
        Given("a player whose multi party holds a character they no longer have");
        var player = TestPlayers.With(parts => parts with
        {
            PartyBook = new PartyBook(null, 1, multiParties: [new MultiParty(1, [new MultiPartySlot("gone", 0)], [], 15001010002, 0, 0)]),
        });

        When("I make their host card");
        var card = player.CoopCard();

        Then("I expect the favorite character at level and rarity one, with the party's title");
        card.MasterCharacterId.Should().Be(player.Profile.FavoriteMasterCharacterId);
        card.CharacterLevel.Should().Be(1);
        card.CharacterRarity.Should().Be(1);
        card.MasterUserTitleId.Should().Be(15001010002);
    }

    [Fact(DisplayName = "Player should not count a chapter as cleared before its first clear")]
    public void Test3()
    {
        Given("a new player");
        var player = TestPlayers.With();

        When("I ask whether they cleared a chapter");
        var hasCleared = player.HasCleared(210038001105);

        Then("I expect not");
        hasCleared.Should().BeFalse();
    }
}
