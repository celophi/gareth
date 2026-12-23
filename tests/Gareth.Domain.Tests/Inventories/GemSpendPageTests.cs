using Gareth.Domain.Inventories;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Inventories;

public class GemSpendPageTests
{
    private static readonly DateTimeOffset Oldest = Wallet.OldestGemSpendKeptAt(Defaults.UtcNow);

    private static readonly GemSpend Older = new(300, "A harvest", Defaults.UtcNow.AddDays(-2));

    private static readonly GemSpend Newer = new(30, "A stamina refill", Defaults.UtcNow.AddDays(-1));

    [Fact(DisplayName = "Gem spend page should show spends from the last three months, newest first")]
    public void Test1()
    {
        Given("an older and a newer spend, one exactly three months old and one a second older");
        var threeMonthsOld = new GemSpend(50, "A shop exchange", Oldest);
        GemSpend[] spends = [Older, threeMonthsOld, new GemSpend(50, "Too old", Oldest.AddSeconds(-1)), Newer];

        When("I make the first page");
        var page = GemSpendPage.Of(spends, Defaults.UtcNow, 0, 10);

        Then("I expect the recent spends newest first, the three-month-old one last, and no next page");
        page.Should().BeEquivalentTo(
            new GemSpendPage(0, 10, [Newer, Older, threeMonthsOld], false),
            options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Gem spend page should start at the first spend and show twenty when no page is asked for")]
    public void Test2()
    {
        Given("twenty-one recent spends");
        var spends = Enumerable.Range(1, 21).Select(minutes => new GemSpend(1, "A harvest", Defaults.UtcNow.AddMinutes(-minutes))).ToArray();

        When("I make a page without an offset or a limit");
        var page = GemSpendPage.Of(spends, Defaults.UtcNow, null, null);

        Then("I expect the first twenty spends, and a next page");
        page.Should().BeEquivalentTo(
            new GemSpendPage(0, GemSpendPage.DefaultLimit, spends[..20], true),
            options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Gem spend page should skip the offset and stop at the limit")]
    public void Test3()
    {
        Given("an older and a newer spend");
        GemSpend[] spends = [Older, Newer];

        When("I make the second page of one");
        var page = GemSpendPage.Of(spends, Defaults.UtcNow, 1, 1);

        Then("I expect the older spend, and no next page");
        page.Should().BeEquivalentTo(new GemSpendPage(1, 1, [Older], false));
    }

    [Theory(DisplayName = "Gem spend page should refuse the page when ")]
    [InlineData("the offset is negative", -1, 20, "Offset -1 and limit 20 make no page.")]
    [InlineData("the limit is zero", 0, 0, "Offset 0 and limit 0 make no page.")]
    [InlineData("the limit is negative", 0, -1, "Offset 0 and limit -1 make no page.")]
    public void Test4(string _, int offset, int limit, string details)
    {
        Given("an older and a newer spend");
        GemSpend[] spends = [Older, Newer];

        When("I make that page");
        var make = () => GemSpendPage.Of(spends, Defaults.UtcNow, offset, limit);

        Then("I expect the page refused by name, with its offset and limit");
        make.Should().Throw<GameException>()
            .Which.Should().BeEquivalentTo(new { ErrorType = GameErrorType.PaymentHistoryPageInvalid, Details = details });
    }
}
