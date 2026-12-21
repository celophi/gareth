using Gareth.Domain.Characters;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Parties;

public class PartyCharactersTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);

    [Fact(DisplayName = "Party characters should keep slot order and blank the empty positions")]
    public void Test1()
    {
        Given("a player whose party 1 has the avatar as main and the companion as sub in slot 1");
        var player = Player.Enroll(AccountNumber.From(1), Now);
        player.SetParties(
            [
                new Party(
                    1,
                    [
                        new PartySlot(StarterRoster.AvatarCharacterId, StarterRoster.CompanionCharacterId, 0, 0),
                        new PartySlot(string.Empty, string.Empty, 0, 0),
                        new PartySlot(string.Empty, string.Empty, 0, 0),
                    ],
                    [],
                    0,
                    0,
                    0),
            ],
            1);

        When("I list the party characters");
        var ids = player.PartyCharacters().Select(member => member.CharacterId).ToList();

        Then("I expect main and sub of slot 1 first, then four blanks");
        ids.Should().Equal(
            StarterRoster.AvatarCharacterId,
            StarterRoster.CompanionCharacterId,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
    }

    [Fact(DisplayName = "Party characters should pad a party with fewer than three slots")]
    public void Test2()
    {
        Given("a player whose party 1 has only one slot");
        var player = Player.Enroll(AccountNumber.From(1), Now);
        player.SetParties([new Party(1, [new PartySlot(StarterRoster.AvatarCharacterId, string.Empty, 0, 0)], [], 0, 0, 0)], 1);

        When("I list the party characters");
        var members = player.PartyCharacters();

        Then("I expect six entries with the avatar first");
        members.Should().HaveCount(6);
        members[0].CharacterId.Should().Be(StarterRoster.AvatarCharacterId);
        members.Skip(1).Should().OnlyContain(member => member == QuestPartyMember.Empty);
    }
}
