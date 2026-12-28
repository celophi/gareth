using Gareth.Domain.Equipments;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Tests.Equipments;

public class GearSetsTests
{
    private const long HollySeriesId = 3002000025;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new();

    public GearSetsTests()
    {
        _masterDataProviderMock
            .Setup(a => a.FindEquipment(It.IsAny<long>()))
            .Returns((long id) => id == 0 ? null : new EquipmentMasterInfo(id, (int)(id % 10)) { MasterEquipmentSeriesId = id / 10 == 1 ? HollySeriesId : 0 });
    }

    [Theory(DisplayName = "Gear sets should find ")]
    [InlineData("an armor set in three armor pieces of one series", new long[] { 11, 12, 13 }, HollySeriesId, 0)]
    [InlineData("an accessory set in three accessories of one series", new long[] { 14, 15, 16 }, 0, HollySeriesId)]
    [InlineData("both sets in all six pieces of one series", new long[] { 11, 12, 13, 14, 15, 16 }, HollySeriesId, HollySeriesId)]
    [InlineData("no set when an armor piece is missing", new long[] { 11, 12 }, 0, 0)]
    [InlineData("no set in pieces that belong to no series", new long[] { 21, 22, 23 }, 0, 0)]
    [InlineData("no set in pieces the game data does not know", new long[] { 0 }, 0, 0)]
    public void Test1(string _, long[] masterEquipmentIds, long armorSeriesId, long accessorySeriesId)
    {
        Given("an ally wearing those pieces");
        var worn = masterEquipmentIds.Select(Piece).ToList();

        When("I look at its gear sets");
        var sets = GearSets.Of(worn, _masterDataProviderMock.Object);

        Then("I expect those sets");
        sets.Should().Be(new GearSets(armorSeriesId, accessorySeriesId));
    }

    [Theory(DisplayName = "Gear sets should say they have a series ")]
    [InlineData("when it is the armor set", HollySeriesId, 0, HollySeriesId, true)]
    [InlineData("when it is the accessory set", 0, HollySeriesId, HollySeriesId, true)]
    [InlineData("not when neither set is that series", 0, 0, HollySeriesId, false)]
    [InlineData("not when asked for no series", 0, 0, 0, false)]
    public void Test2(string _, long armorSeriesId, long accessorySeriesId, long asked, bool expected)
    {
        Given("an ally's gear sets");
        var sets = new GearSets(armorSeriesId, accessorySeriesId);

        When("I ask whether it has the series");
        var has = sets.Has(asked);

        Then("I expect the answer");
        has.Should().Be(expected);
    }

    private static EquipmentRecord Piece(long masterEquipmentId) =>
        new($"e{masterEquipmentId}", masterEquipmentId, 3, 1, 0, 0, [], "c1", false, Defaults.RegisteredAt);
}
