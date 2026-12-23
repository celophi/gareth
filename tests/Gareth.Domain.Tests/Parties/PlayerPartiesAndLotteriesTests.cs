using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Parties;

public class PlayerPartiesAndLotteriesTests
{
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

    [Fact(DisplayName = "Confirming the tutorial lottery twice should count it once")]
    public void Test2()
    {
        Given("a newly enrolled player who confirmed the tutorial lottery once");
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
        player.ConfirmTutorialLottery(Player.TutorialLotteryId, Defaults.UtcNow);

        When("I confirm the tutorial lottery again");
        var lottery = player.ConfirmTutorialLottery(Player.TutorialLotteryId, Defaults.UtcNow);

        Then("I expect a draw count of one");
        lottery.DrawCount.Should().Be(1);
    }

    [Fact(DisplayName = "The daily draw count should count draws on the same day")]
    public void Test3()
    {
        Given("a lottery drawn twice today");
        var lottery = DrawnTwiceToday();

        When("I read its daily count later today");
        var laterToday = lottery.DailyDrawCountAt(Defaults.UtcNow.AddHours(2), GameRegion.Americas);

        Then("I expect two draws today");
        laterToday.Should().Be(2);
    }

    [Fact(DisplayName = "The daily draw count should reset on the next day")]
    public void Test4()
    {
        Given("a lottery drawn twice today");
        var lottery = DrawnTwiceToday();

        When("I read its daily count tomorrow, before drawing");
        var tomorrowBeforeDrawing = lottery.DailyDrawCountAt(Defaults.UtcNow.AddDays(1), GameRegion.Americas);

        Then("I expect none tomorrow before drawing");
        tomorrowBeforeDrawing.Should().Be(0);
    }

    [Fact(DisplayName = "The daily draw count should start again from one when drawn on the next day, keeping the total")]
    public void Test5()
    {
        Given("a lottery drawn twice today");
        var lottery = DrawnTwiceToday();

        When("I draw again tomorrow");
        var tomorrow = lottery.DrawnAt(Defaults.UtcNow.AddDays(1), GameRegion.Americas);

        Then("I expect one draw tomorrow, three in total");
        tomorrow.DailyDrawCountAt(Defaults.UtcNow.AddDays(1), GameRegion.Americas).Should().Be(1);
        tomorrow.DrawCount.Should().Be(3);
    }

    #region Helpers

    private static LotteryRecord DrawnTwiceToday() =>
        new LotteryRecord(6002000201, 0, Defaults.RegisteredAt, Defaults.RegisteredAt)
            .DrawnAt(Defaults.UtcNow, GameRegion.Americas)
            .DrawnAt(Defaults.UtcNow.AddHours(1), GameRegion.Americas);

    #endregion
}
