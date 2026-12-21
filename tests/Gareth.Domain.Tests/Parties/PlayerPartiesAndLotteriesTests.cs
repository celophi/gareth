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
        Given("a newly enrolled player");
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);

        When("I confirm the tutorial lottery twice");
        player.ConfirmTutorialLottery(Player.TutorialLotteryId, Defaults.UtcNow);
        var lottery = player.ConfirmTutorialLottery(Player.TutorialLotteryId, Defaults.UtcNow);

        Then("I expect a draw count of one");
        lottery.DrawCount.Should().Be(1);
    }

    [Fact(DisplayName = "The daily draw count should count draws on the same day and reset on the next")]
    public void Test3()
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

}
