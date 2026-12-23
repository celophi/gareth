using Gareth.Domain.Gifts;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Gifts;

public class GiftBoxTests
{
    [Theory(DisplayName = "Gift box should drop received gifts and count on from the highest gift number when it is loaded with ")]
    [InlineData("no stored counter, as a player saved before the counter", 0, 5)]
    [InlineData("a stored counter past every gift", 9, 9)]
    public void Test1(string _, int storedCounter, int expectedCounter)
    {
        Given("a stored box with two received gifts, one gift still to receive and an id the server didn't make");
        GiftRecord[] stored =
        [
            Gift("g00000001", Defaults.UtcNow),
            Gift("g00000002", null),
            Gift("g00000005", Defaults.UtcNow),
            Gift("seeded", null),
        ];

        When("I load the box");
        var box = new GiftBox(stored, PossessionExtensions.None, storedCounter);

        Then("I expect only the gifts still to receive, and the counter at the highest number");
        box.Gifts.Select(gift => gift.GiftId).Should().Equal("g00000002", "seeded");
        box.LastGiftNumber.Should().Be(expectedCounter);
    }

    #region Helpers

    private static GiftRecord Gift(string giftId, DateTimeOffset? receivedAt) =>
        new(giftId, RewardType.Item, 1, 1, 430000000001, Defaults.RegisteredAt, receivedAt);

    #endregion
}
