using Gareth.Domain.Lotteries;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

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

    [Theory(DisplayName = "A lottery book should restore a missing tutorial record from the tutorial steps when")]
    [InlineData("the draw step was done", true, 1)]
    [InlineData("the draw step was not done", false, 0)]
    public void Test3(string _, bool wasDrawn, int expectedDrawCount)
    {
        Given("a lottery book with no records");
        var book = new LotteryBook([]);

        When("I restore the tutorial record");
        book.RestoreTutorial(wasDrawn, Defaults.RegisteredAt);

        Then("I expect the tutorial record with that many draws");
        book.Of(LotteryBook.TutorialLotteryId)!.DrawCount.Should().Be(expectedDrawCount);
    }
}
