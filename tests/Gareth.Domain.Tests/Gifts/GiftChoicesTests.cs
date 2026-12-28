using Gareth.Domain.Gifts;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Gifts;

public class GiftChoicesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
    private static readonly ReleaseWindow OutYesterday = new(new DateTime(2026, 12, 13), null, false);
    private static readonly ReleaseWindow OutTomorrow = new(new DateTime(2026, 12, 15), null, false);
    private static readonly ReleaseWindow GoneSinceYesterday = new(new DateTime(2026, 12, 1), new DateTime(2026, 12, 13), false);
    private static readonly ReleaseWindow OutAtLocalNoon = new(new DateTime(2026, 12, 14, 12, 0, 0), null, true);

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    [Fact(DisplayName = "Gift choices should always offer Spirit Crystals and Lucre")]
    public void Test1()
    {
        When("I list the choices of a game without items, allies or memory gems");
        var choices = GiftChoices.At(_masterDataProviderMock.Object, Now);

        Then("I expect crystals, and Lucre as its point");
        choices.Should().Equal(
            new GiftChoice(RewardType.Gem, 0, 1_000_000),
            new GiftChoice(RewardType.Point, 401010001, 10_000_000));
    }

    [Fact(DisplayName = "Gift choices should offer items, allies and memory gems by name, up to a stack of an item and ten of the others")]
    public void Test2()
    {
        Given("one of each that is out");
        _masterDataProviderMock.Setup(a => a.InventoryItems).Returns([new InventoryItemMasterInfo(1020001, 99999, OutYesterday)]);
        _masterDataProviderMock.Setup(a => a.ObtainableCharacters).Returns([new ObtainableMasterInfo(600210302001, "Angela (Magic Power in Bloom)", 4, OutYesterday)]);
        _masterDataProviderMock.Setup(a => a.ObtainableMemoryGems).Returns([new ObtainableMasterInfo(4001010003, "Cibba", 2, OutYesterday)]);

        When("I list the choices");
        var choices = GiftChoices.At(_masterDataProviderMock.Object, Now);

        Then("I expect them after the crystals and the Lucre");
        choices.Skip(2).Should().Equal(
            new GiftChoice(RewardType.Item, 1020001, 99999),
            new GiftChoice(RewardType.Character, 600210302001, 10) { Name = "Angela (Magic Power in Bloom)", Rarity = 4 },
            new GiftChoice(RewardType.MemoryGem, 4001010003, 10) { Name = "Cibba", Rarity = 2 });
    }

    [Fact(DisplayName = "Gift choices should leave out what the game has not brought out yet in every region, and keep what it stopped giving")]
    public void Test3()
    {
        Given("allies that come out tomorrow, that are out only in some regions, that never came out, and that are no longer given");
        _masterDataProviderMock.Setup(a => a.ObtainableCharacters).Returns(
        [
            new ObtainableMasterInfo(1, "Tomorrow", 3, OutTomorrow),
            new ObtainableMasterInfo(2, "Out in Asia only", 3, OutAtLocalNoon),
            new ObtainableMasterInfo(3, "Never", 3, ReleaseWindow.Never),
            new ObtainableMasterInfo(4, "No longer given", 3, GoneSinceYesterday),
        ]);

        When("I list the choices");
        var choices = GiftChoices.At(_masterDataProviderMock.Object, Now);

        Then("I expect only the one players may already have");
        choices.Where(choice => choice.RewardType == RewardType.Character).Select(choice => choice.Name).Should().Equal("No longer given");
    }
}
