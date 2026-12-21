using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Exchanges;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Lotteries;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Missions;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;
using Gareth.Domain.Tutorials;

namespace Gareth.Api.Tests.Unit.Domain;

public class PlayerPartiesAndLotteriesTests
{
    private static Party PartyWith(int partyId, string mainCharacterId) =>
        new(partyId, [new PartySlot(mainCharacterId, string.Empty, 0, 0)], [], 0, 0, 0);

    private static Player ReconstitutedWith(IEnumerable<long> completedTutorialIds, IReadOnlyList<Party>? parties = null) =>
        Player.Reconstitute(
            AccountNumber.From(Defaults.AccountNumber),
            PlayerProfile.Unnamed,
            new TutorialLog(completedTutorialIds),
            GameRegion.Americas,
            UserRank.Starting,
            Defaults.RegisteredAt,
            Wallet.Empty,
            Armory.Empty,
            Roster.Empty,
            new PartyBook(parties, Player.StarterPartyId),
            QuestLog.Empty,
            StaminaBars.Full,
            GiftBox.Empty,
            new LotteryBook([]),
            ExchangeLedger.Empty,
            LoginBonusCalendar.Empty, MemoryGemCase.Empty, MissionLog.Empty);

    [Fact(DisplayName = "Setting no parties should keep the parties the player already has")]
    public void Test1()
    {
        Given("a newly enrolled player");
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);

        When("I set an empty party list");
        player.SetParties([], 1);

        Then("I expect all starter parties to remain, and the quest result party to still have six entries");
        player.PartiesOrStarter().Should().HaveCount(Player.PartyMaxCount);
        player.PartyCharacters().Should().HaveCount(Player.PartySlotCount * 2);
    }

    [Fact(DisplayName = "Setting some parties should replace those parties by id and keep the others")]
    public void Test2()
    {
        Given("a newly enrolled player");
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);

        When("I set only party 2");
        player.SetParties([PartyWith(2, StarterRoster.CompanionCharacterId)], 2);

        Then("I expect seven parties, party 2 changed and party 2 selected");
        var parties = player.PartiesOrStarter();
        parties.Select(party => party.PartyId).Should().Equal(Enumerable.Range(1, Player.PartyMaxCount));
        parties.Single(party => party.PartyId == 2).Slots[0].MainCharacterId.Should().Be(StarterRoster.CompanionCharacterId);
        player.SelectedPartyId.Should().Be(2);
    }

    [Fact(DisplayName = "Selecting a party that does not exist should keep the current selection")]
    public void Test3()
    {
        Given("a newly enrolled player");
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);

        When("I set parties and select party 99");
        player.SetParties([PartyWith(1, StarterRoster.AvatarCharacterId)], 99);

        Then("I expect party 1 to stay selected");
        player.SelectedPartyId.Should().Be(Player.StarterPartyId);
    }

    [Fact(DisplayName = "A player stored with an empty party list should fall back to the starter parties")]
    public void Test4()
    {
        Given("a player document whose parties were wiped");
        var player = ReconstitutedWith([], []);

        When("I list the parties");
        var parties = player.PartiesOrStarter();

        Then("I expect the starter parties");
        parties.Should().HaveCount(Player.PartyMaxCount);
    }

    [Fact(DisplayName = "A player stored before lottery records existed should get the tutorial lottery, still open")]
    public void Test5()
    {
        Given("a player document without lotteries that has not finished the tutorial lottery");
        var player = ReconstitutedWith([14001000001]);

        When("I look up the tutorial lottery");
        var lottery = player.LotteryOf(Player.TutorialLotteryId);

        Then("I expect an undrawn tutorial lottery");
        lottery.Should().NotBeNull();
        lottery!.DrawCount.Should().Be(0);
        player.HasConfirmedTutorialLottery.Should().BeFalse();
    }

    [Fact(DisplayName = "A player stored before lottery records existed, past the tutorial lottery step, should get it already confirmed")]
    public void Test6()
    {
        Given("a player document without lotteries that has completed the tutorial lottery step");
        var player = ReconstitutedWith([14001000001, Player.TutorialLotteryStepId]);

        When("I look up the tutorial lottery");
        var lottery = player.LotteryOf(Player.TutorialLotteryId);

        Then("I expect it to be confirmed");
        lottery!.DrawCount.Should().Be(1);
        player.HasConfirmedTutorialLottery.Should().BeTrue();
    }

    [Fact(DisplayName = "Confirming the tutorial lottery twice should count it once")]
    public void Test7()
    {
        Given("a newly enrolled player");
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);

        When("I confirm the tutorial lottery twice");
        player.ConfirmTutorialLottery(Player.TutorialLotteryId, Defaults.UtcNow);
        var lottery = player.ConfirmTutorialLottery(Player.TutorialLotteryId, Defaults.UtcNow);

        Then("I expect a draw count of one");
        lottery.DrawCount.Should().Be(1);
    }

    [Fact(DisplayName = "The daily draw count should count draws on the same day and reset on the next")]
    public void Test8()
    {
        Given("a lottery drawn twice today");
        var lottery = new LotteryRecord(6002000201, 0, Defaults.RegisteredAt, Defaults.RegisteredAt)
            .DrawnAt(Defaults.UtcNow, GameRegion.Americas)
            .DrawnAt(Defaults.UtcNow.AddHours(1), GameRegion.Americas);

        When("I read its daily count later today and tomorrow, and draw again tomorrow");
        var laterToday = lottery.DailyDrawCountAt(Defaults.UtcNow.AddHours(2), GameRegion.Americas);
        var tomorrowBeforeDrawing = lottery.DailyDrawCountAt(Defaults.UtcNow.AddDays(1), GameRegion.Americas);
        var tomorrow = lottery.DrawnAt(Defaults.UtcNow.AddDays(1), GameRegion.Americas);

        Then("I expect two draws today, none tomorrow before drawing, and one tomorrow after, three in total");
        laterToday.Should().Be(2);
        tomorrowBeforeDrawing.Should().Be(0);
        tomorrow.DailyDrawCountAt(Defaults.UtcNow.AddDays(1), GameRegion.Americas).Should().Be(1);
        tomorrow.DrawCount.Should().Be(3);
    }

    [Fact(DisplayName = "A lottery should reach its limit at the limit draw count, and never when the limit is zero")]
    public void Test9()
    {
        Given("a lottery drawn once");
        var lottery = new LotteryRecord(6002000201, 1, Defaults.UtcNow, Defaults.RegisteredAt);

        When("I check limits of one, two and zero draws");
        var limits = new[] { 1, 2, 0 }.Select(lottery.HasReachedLimit).ToList();

        Then("I expect a limit of one to be reached, two not to be, and zero to mean no limit");
        limits.Should().Equal(true, false, false);
    }

    [Fact(DisplayName = "A new player should own two companions but start with the avatar alone in every party, since the tutorial's party edit places the third listed character in slot 1 and the second in slot 2")]
    public void Test10()
    {
        Given("a newly enrolled player");
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);

        When("I list the parties and the characters");
        var parties = player.PartiesOrStarter();
        var characters = player.AllCharacters();

        Then("I expect the avatar and two companions owned, and only the avatar placed");
        characters.Select(character => character.CharacterId).Should().Equal(
            StarterRoster.AvatarCharacterId,
            StarterRoster.CompanionCharacterId,
            StarterRoster.SecondCompanionCharacterId);
        parties.Should().AllSatisfy(party => party.Slots.Select(slot => slot.MainCharacterId).Should()
            .Equal(StarterRoster.AvatarCharacterId, string.Empty, string.Empty));
    }

    [Fact(DisplayName = "A character drawn by a new player should get an id that no starter character uses")]
    public void Test11()
    {
        Given("a newly enrolled player");
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);

        When("the player is granted a character");
        player.GrantCharacter(600210302002, 3, 3201000029, Defaults.RegisteredAt);

        Then("I expect every owned character to have its own id");
        player.AllCharacters().Select(character => character.CharacterId).Should().HaveCount(4).And.OnlyHaveUniqueItems();
    }
}
