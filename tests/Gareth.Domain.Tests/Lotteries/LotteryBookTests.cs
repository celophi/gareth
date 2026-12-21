using Gareth.Domain.Lotteries;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Lotteries;

public class LotteryBookTests
{
    [Fact(DisplayName = "A lottery book without a tutorial record should not count the tutorial lottery as confirmed")]
    public void Test1()
    {
        Given("a lottery book with no records");
        var book = new LotteryBook([]);

        When("I ask whether the tutorial lottery is confirmed");
        var isConfirmed = book.HasConfirmedTutorial;

        Then("I expect no");
        isConfirmed.Should().BeFalse();
    }

    [Fact(DisplayName = "A lottery book should start a drawn record when it confirms a lottery it has no record of")]
    public void Test2()
    {
        Given("a lottery book with no records");
        var book = new LotteryBook([]);

        When("I confirm the tutorial lottery");
        var record = book.ConfirmTutorial(LotteryBook.TutorialLotteryId, Defaults.UtcNow, GameRegion.Americas);

        Then("I expect one draw recorded, and the tutorial lottery confirmed");
        record.DrawCount.Should().Be(1);
        book.HasConfirmedTutorial.Should().BeTrue();
    }

}
