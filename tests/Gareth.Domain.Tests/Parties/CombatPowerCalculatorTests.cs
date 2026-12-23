using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Parties;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Tests.Parties;

public class CombatPowerCalculatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 0, 0, 0, TimeSpan.Zero);

    [Theory(DisplayName = "Original party examples should stay close to the first-pass score")]
    [InlineData(2657, 257, 1336, 1034, 831, 1079, 238, 8, 7980)]
    [InlineData(3394, 307, 1766, 1431, 940, 1038, 306, 8, 9826)]
    [InlineData(3117, 306, 1261, 1413, 691, 849, 181, 10, 7978)]
    [InlineData(2576, 333, 907, 1096, 873, 799, 175, 10, 7133)]
    [InlineData(1397, 247, 511, 429, 647, 472, 220, 9, 4765)]
    public void Test1(
        int hp, int mp, int phyAtk, int phyDef, int magAtk, int magDef, int luck, int weaponType, int originalPower)
    {
        Given("seven displayed character stats and their matching original-game party power");
        var stats = new CombatStats(hp, mp, phyAtk, phyDef, magAtk, magDef, luck);
        var provider = Provider(stats, weaponType);
        var character = Character();

        When("I estimate power with the original master-data coefficients");
        var power = CombatPowerCalculator.Calculate(character, [], null, provider.Object);

        Then("the first-pass score is within fourteen points of the original screenshot");
        Math.Abs(power - originalPower).Should().BeLessThanOrEqualTo(14);
    }

    [Fact(DisplayName = "A percentage equipment bonus should increase power from the character stat, not flat gear")]
    public void Test2()
    {
        Given("a physical ally with 500 physical attack and a ring that grants ten percent more");
        var provider = Provider(new CombatStats(1000, 100, 500, 500, 500, 500, 100), 8);
        provider.Setup(master => master.FindEquipment(200)).Returns(new EquipmentMasterInfo(200, 5));
        provider.Setup(master => master.FindEquipmentMainOption(300)).Returns(
            new EquipmentMainOptionMasterInfo(300, 3, 2, false) { MainOptionStatusGroupId = 302 });
        provider.Setup(master => master.FindEquipmentMainOptionStatus(302, 20)).Returns(11_000);
        var ring = Equipment(200, 300);

        When("I compare party power with and without the ring");
        var without = CombatPowerCalculator.Calculate(Character(), [], null, provider.Object);
        var with = CombatPowerCalculator.Calculate(Character(), [ring], null, provider.Object);

        Then("the ring contributes sixty power through fifty added physical attack");
        (with - without).Should().Be(60);
    }

    [Fact(DisplayName = "An equipment series bonus should need all three matching pieces")]
    public void Test3()
    {
        Given("two or three armor pieces from a set that grants eighteen percent physical attack");
        var provider = Provider(new CombatStats(1000, 100, 500, 500, 500, 500, 100), 8);
        for (var index = 1; index <= 3; index++)
        {
            var equipmentId = 200 + index;
            provider.Setup(master => master.FindEquipment(equipmentId)).Returns(
                new EquipmentMasterInfo(equipmentId, index) { MasterEquipmentSeriesId = 500 });
        }

        provider.Setup(master => master.FindEquipmentSeries(500)).Returns(
            new EquipmentSeriesMasterInfo(500, 1, 3, 2, 11_800, 0));
        var pieces = Enumerable.Range(1, 3).Select(index => Equipment(200 + index, 0)).ToList();

        When("I compare the scores with two pieces and three pieces");
        var two = CombatPowerCalculator.Calculate(Character(), pieces.Take(2).ToList(), null, provider.Object);
        var three = CombatPowerCalculator.Calculate(Character(), pieces, null, provider.Object);

        Then("only the complete set gains one hundred and eight power");
        (three - two).Should().Be(108);
    }

    private static Mock<IMasterDataProvider> Provider(CombatStats stats, int weaponType)
    {
        var provider = new Mock<IMasterDataProvider> { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
        provider.Setup(master => master.GetCharacter(1)).Returns(
            new CharacterMasterInfo(1, 5, 10) { MasterCharacterStatusId = 2 });
        provider.Setup(master => master.FindCharacterStatus(2)).Returns(new CharacterStatusMasterInfo(2, stats, stats, stats));
        provider.Setup(master => master.WeaponTypeOf(10)).Returns(weaponType);
        return provider;
    }

    private static CharacterRecord Character() => new("c1", 1, 5, 1, 0, 10, Now);

    private static EquipmentRecord Equipment(long masterEquipmentId, long masterOptionId) =>
        new($"e{masterEquipmentId}", masterEquipmentId, 5, 20, 0, masterOptionId, [], "c1", false, Now);
}
