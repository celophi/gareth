using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Friends;
using Gareth.Domain.Inventories;
using Gareth.Domain.Invites;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Players;

public sealed class PlayerTransferTests
{
    private const long TargetVersion = 3;

    private readonly Player _target = TestPlayers.With(parts => parts with { Number = AccountNumber.From(2), Version = TargetVersion });

    [Fact(DisplayName = "A player replaced by an imported one should keep its number and version and take over the progress")]
    public void Test1()
    {
        Given("Trevor's save from another server, with progress and with ties to that server");
        var imported = Trevor();

        When("I replace the player with it");
        var player = _target.ReplacedBy(imported, TargetVersion);

        Then("I expect the player's own number and version with Trevor's progress");
        player.Number.Value.Should().Be(2);
        player.Version.Should().Be(TargetVersion);
        player.Profile.Name.Should().Be("Trevor");
        player.Rank.Level.Should().Be(9);
        player.Gems.Should().Be(120);
        player.QuestChapters.Should().ContainSingle();

        Then("I expect none of the ties to the other server");
        ShouldHaveNoServerTies(player);
    }

    [Fact(DisplayName = "A player without server ties should keep changes made since it was loaded, and leave the original as it was")]
    public void Test2()
    {
        Given("Trevor, who has just changed his name");
        var trevor = Trevor();
        trevor.UpdateProfile("Trev", null, null, null);

        When("I take his save without its ties to the server");
        var save = trevor.WithoutServerTies();

        Then("I expect the new name, no ties, and Trevor still in his battle");
        save.Profile.Name.Should().Be("Trev");
        save.Number.Should().Be(trevor.Number);
        ShouldHaveNoServerTies(save);
        trevor.QuestBattle.Should().NotBeNull();
        trevor.InvitedBy.Should().NotBeNull();
    }

    [Fact(DisplayName = "A player should not be replaced when it was saved after the import was prepared")]
    public void Test3()
    {
        When("I replace the player with an import prepared at an older version");
        var replace = () => _target.ReplacedBy(Trevor(), TargetVersion - 1);

        Then("I expect the refusal");
        replace.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.AccountTransferChanged);
    }

    [Theory(DisplayName = "A player should not be replaced by a save whose ")]
    [InlineData("crystals are below zero", -500, 1, 1, "*amount*")]
    [InlineData("crystals are above the limit", Wallet.GemLimit + 1, 1, 1, "*amount*")]
    [InlineData("items are below zero", 1, -1, 1, "*amount*")]
    [InlineData("items are above the limit", 1, Balances.ItemLimit + 1, 1, "*amount*")]
    [InlineData("points are above the limit", 1, 1, Balances.PointLimit + 1, "*amount*")]
    public void Test4(string _, int gems, int items, int points, string details)
    {
        Given("a save with those amounts");
        var imported = TestPlayers.With(parts => parts with { Wallet = new Wallet(gems, [new Balance(1020001, items)], [new Balance(401010001, points)], []) });

        When("I replace the player with it");
        var replace = () => _target.ReplacedBy(imported, TargetVersion);

        Then("I expect the refusal to say what is wrong");
        ShouldBeRefused(replace, details);
    }

    [Fact(DisplayName = "A player should be replaced by a save whose amounts are exactly at the limits")]
    public void Test5()
    {
        Given("a save with as much as the game allows");
        var imported = TestPlayers.With(parts => parts with
        {
            Wallet = new Wallet(Wallet.GemLimit, [new Balance(1020001, Balances.ItemLimit)], [new Balance(401010001, Balances.PointLimit)], []),
        });

        When("I replace the player with it");
        var player = _target.ReplacedBy(imported, TargetVersion);

        Then("I expect the amounts taken over");
        player.Gems.Should().Be(Wallet.GemLimit);
    }

    [Fact(DisplayName = "A player should not be replaced by a save without a registration date")]
    public void Test6()
    {
        Given("a save registered at the start of 1970, as one with no date is");
        var imported = TestPlayers.With(parts => parts with { RegisteredAt = DateTimeOffset.UnixEpoch });

        When("I replace the player with it");
        var replace = () => _target.ReplacedBy(imported, TargetVersion);

        Then("I expect the refusal to say what is wrong");
        ShouldBeRefused(replace, "*registration date*");
    }

    [Theory(DisplayName = "A player should not be replaced by a save whose characters ")]
    [InlineData("include the same id twice", "c00000003", "c00000003", 3, "*same character id twice*")]
    [InlineData("include a starter character's id", "c00000003", StarterRoster.AvatarCharacterId, 3, "*same character id twice*")]
    [InlineData("have a higher id than the last one given", "c00000003", "c00000009", 8, "*character an id that is already used*")]
    public void Test7(string _, string first, string second, int sequence, string details)
    {
        Given("a save with those characters");
        var imported = TestPlayers.With(parts => parts with { Roster = RosterOf(sequence, first, second) });

        When("I replace the player with it");
        var replace = () => _target.ReplacedBy(imported, TargetVersion);

        Then("I expect the refusal to say what is wrong");
        ShouldBeRefused(replace, details);
    }

    [Theory(DisplayName = "A player should not be replaced by a save whose equipment ")]
    [InlineData("includes the same id twice", "e00000001", 1, "*same equipment id twice*")]
    [InlineData("has a higher id than the last one given", "e00000005", 4, "*equipment an id that is already used*")]
    public void Test8(string _, string second, int sequence, string details)
    {
        Given("a save with that equipment");
        var imported = TestPlayers.With(parts => parts with { Armory = new Armory([EquipmentOf("e00000001"), EquipmentOf(second)], sequence) });

        When("I replace the player with it");
        var replace = () => _target.ReplacedBy(imported, TargetVersion);

        Then("I expect the refusal to say what is wrong");
        ShouldBeRefused(replace, details);
    }

    [Theory(DisplayName = "A player should not be replaced by a save whose memory gems ")]
    [InlineData("include the same id twice", "m00000001", 1, "*same memory gem id twice*")]
    [InlineData("have a higher id than the last one given", "m00000005", 4, "*memory gem an id that is already used*")]
    public void Test9(string _, string second, int sequence, string details)
    {
        Given("a save with those memory gems");
        var imported = TestPlayers.With(parts => parts with { MemoryGemCase = new MemoryGemCase([GemOf("m00000001"), GemOf(second)], sequence) });

        When("I replace the player with it");
        var replace = () => _target.ReplacedBy(imported, TargetVersion);

        Then("I expect the refusal to say what is wrong");
        ShouldBeRefused(replace, details);
    }

    private static void ShouldBeRefused(Func<Player> replace, string details)
    {
        var refusal = replace.Should().Throw<GameException>().Which;
        refusal.ErrorType.Should().Be(GameErrorType.AccountTransferInvalid);
        refusal.Details.Should().Match(details);
    }

    private static void ShouldHaveNoServerTies(Player player)
    {
        player.QuestBattle.Should().BeNull();
        player.LastPaidQuestDrops.Should().BeNull();
        player.HelperUses.Should().BeEmpty();
        player.InvitedBy.Should().BeNull();
        player.RankingRecords.Should().ContainSingle().Which.ReportedUserIds.Should().BeEmpty();
    }

    private static Player Trevor() => TestPlayers.With(parts => parts with
    {
        Number = AccountNumber.From(6),
        Version = 40,
        Profile = PlayerProfile.Unnamed with { Name = "Trevor" },
        Rank = new UserRank(900, 9),
        Wallet = new Wallet(120, [], [], []),
        Roster = RosterOf(3, "c00000003"),
        QuestLog = new QuestLog(
            [QuestChapterRecord.Unplayed(210010001101)],
            new QuestBattle(210010001102, []),
            new PaidQuestDrops(210010001101, [271021001102])),
        RankingLog = new RankingLog([RankingRecord.Fresh(320000001001) with { ReportedUserIds = [1000004] }]),
        HelperLog = new HelperLog([new HelperUse(AccountNumber.From(4), 1, Defaults.RegisteredAt)]),
        Invitation = new Invitation(AccountNumber.From(3), []),
    });

    private static Roster RosterOf(int sequence, params string[] characterIds) => new(
        characterIds.Select(id => new CharacterRecord(id, 600210305001, 3, 1, 0, 3201000021, Defaults.RegisteredAt)),
        [],
        sequence,
        [],
        [],
        StarterRoster.HoneycombMasterCharacterId);

    private static EquipmentRecord EquipmentOf(string id) => new(id, 3001001101, 2, 1, 0, 3004010101, [], string.Empty, false, Defaults.RegisteredAt);

    private static MemoryGemRecord GemOf(string id) => new(id, 700000001, 0, 1, 0, string.Empty, false, Defaults.RegisteredAt);
}
