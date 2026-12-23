using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Parties;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Tests.Parties;

public class CombatPowerCalculatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 0, 0, 0, TimeSpan.Zero);

    private static readonly (string Name, long Value)[] Coefficients =
    [
        (Defines.PartyHpCoefficient, 4_000),
        (Defines.PartyMpCoefficient, 30_000),
        (Defines.PartyPhyAtkCoefficientForPhy, 12_000),
        (Defines.PartyPhyAtkCoefficientForMag, 10_000),
        (Defines.PartyPhyDefCoefficient, 12_000),
        (Defines.PartyMagAtkCoefficientForPhy, 10_000),
        (Defines.PartyMagAtkCoefficientForMag, 12_000),
        (Defines.PartyMagDefCoefficient, 12_000),
        (Defines.PartyLuckCoefficient, 50_000),
    ];

    [Theory(DisplayName = "Combat power calculator should land within fourteen points of the original game's power for ")]
    [InlineData("the first physical fighter on the party screen", 2657, 257, 1336, 1034, 831, 1079, 238, 8, 7980)]
    [InlineData("the second physical fighter on the party screen", 3394, 307, 1766, 1431, 940, 1038, 306, 8, 9826)]
    [InlineData("the third physical fighter on the party screen", 3117, 306, 1261, 1413, 691, 849, 181, 10, 7978)]
    [InlineData("the fourth physical fighter on the party screen", 2576, 333, 907, 1096, 873, 799, 175, 10, 7133)]
    [InlineData("the staff user on the party screen", 1397, 247, 511, 429, 647, 472, 220, 9, 4765)]
    public void Test1(
        string _, int hp, int mp, int phyAtk, int phyDef, int magAtk, int magDef, int luck, int weaponType, int originalPower)
    {
        Given("seven stats shown in the original game and the power it showed with them");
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
        Given("a physical ally with 500 physical attack, its power without gear, and a ring that grants ten percent more");
        var provider = Provider(new CombatStats(1000, 100, 500, 500, 500, 500, 100), 8);
        provider.Setup(master => master.FindEquipment(200)).Returns(new EquipmentMasterInfo(200, 5));
        provider.Setup(master => master.FindEquipmentMainOption(300)).Returns(
            new EquipmentMainOptionMasterInfo(300, 3, 2, false) { MainOptionStatusGroupId = 302 });
        provider.Setup(master => master.FindEquipmentMainOptionStatus(302, 20)).Returns(11_000);
        var ring = Equipment(200, 300);
        var without = CombatPowerCalculator.Calculate(Character(), [], null, provider.Object);

        When("I work out its power wearing the ring");
        var with = CombatPowerCalculator.Calculate(Character(), [ring], null, provider.Object);

        Then("the ring contributes sixty power through fifty added physical attack");
        (with - without).Should().Be(60);
    }

    [Fact(DisplayName = "An equipment series bonus should need all three matching pieces")]
    public void Test3()
    {
        Given("three armor pieces from a set that grants eighteen percent physical attack, and the power wearing only two of them");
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
        var two = CombatPowerCalculator.Calculate(Character(), pieces.Take(2).ToList(), null, provider.Object);

        When("I work out its power wearing all three");
        var three = CombatPowerCalculator.Calculate(Character(), pieces, null, provider.Object);

        Then("only the complete set gains one hundred and eight power");
        (three - two).Should().Be(108);
    }

    [Fact(DisplayName = "Combat power calculator should give no power to a character the game data doesn't know")]
    public void Test4()
    {
        Given("game data without the character");
        var provider = new Mock<IMasterDataProvider> { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character(), [], null, provider.Object);

        Then("I expect none");
        power.Should().Be(0);
    }

    [Fact(DisplayName = "Combat power calculator should give no power to a character whose stats the game data doesn't have")]
    public void Test5()
    {
        Given("game data with the character but not its stats");
        var provider = Provider(HpOnly(1000), 8);
        provider.Setup(master => master.FindCharacterStatus(2)).Returns((CharacterStatusMasterInfo?)null);

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character(), [], null, provider.Object);

        Then("I expect none");
        power.Should().Be(0);
    }

    [Theory(DisplayName = "Combat power calculator should grow HP from the lowest to the highest, then on to the limit break highest, for ")]
    [InlineData("level 1", 1, 400)]
    [InlineData("level 50, the highest before limit breaks", 50, 800)]
    [InlineData("level 60, the highest after five limit breaks", 60, 1200)]
    public void Test6(string _, int level, long expected)
    {
        Given("a character from 1,000 HP at level 1 to 2,000 at level 50 and 3,000 at level 60, with HP weighted at 4,000 in 10,000");
        var provider = Provider(new CharacterStatusMasterInfo(2, HpOnly(1000), HpOnly(2000), HpOnly(3000)), 8);
        SetUpLevels(provider);

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character() with { Level = level }, [], null, provider.Object);

        Then("I expect four tenths of its HP");
        power.Should().Be(expected);
    }

    [Fact(DisplayName = "Combat power calculator should use the awakened stats for a character above the highest rarity")]
    public void Test7()
    {
        Given("a rarity 6 character whose awakened stats give 5,000 HP");
        var provider = Provider(HpOnly(1000), 8);
        SetUpLevels(provider);
        provider.Setup(master => master.GetCharacter(1)).Returns(
            new CharacterMasterInfo(1, 6, 10) { MasterCharacterStatusId = 2, MasterCharacterAwakingStatusId = 3 });
        provider.Setup(master => master.FindCharacterAwakingStatus(3)).Returns(HpOnly(5000));

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character() with { Rarity = 6 }, [], null, provider.Object);

        Then("I expect four tenths of 5,000");
        power.Should().Be(2000);
    }

    [Fact(DisplayName = "Combat power calculator should add the HP of the mana board panels the character opened, and no others")]
    public void Test8()
    {
        Given("a character with 1,000 HP that opened a 500 HP panel but not a 700 HP one");
        var provider = Provider(HpOnly(1000), 8);
        SetUpLevels(provider);
        provider.Setup(master => master.ManaBoardPanelsOf(1)).Returns(
        [
            new ManaBoardPanelMasterInfo(77, 1, 1, 1, 1, [], RewardValue: 500, RewardType: 1),
            new ManaBoardPanelMasterInfo(78, 1, 1, 1, 2, [], RewardValue: 700, RewardType: 1),
        ]);

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character() with { ManaBoardPanelIds = [77] }, [], null, provider.Object);

        Then("I expect four tenths of 1,500");
        power.Should().Be(600);
    }

    [Fact(DisplayName = "Combat power calculator should add the HP the character drank from status water")]
    public void Test9()
    {
        Given("a character with 1,000 HP that drank three 50 HP waters");
        var provider = Provider(HpOnly(1000), 8);
        provider.Setup(master => master.FindStatusWaterItem(900)).Returns(new StatusWaterItemMasterInfo(900, 1, 50));

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character() with { StatusItems = [new Balance(900, 3)] }, [], null, provider.Object);

        Then("I expect four tenths of 1,150");
        power.Should().Be(460);
    }

    [Fact(DisplayName = "Combat power calculator should add the HP of the memory gem the character wears, at its level and rarity")]
    public void Test10()
    {
        Given("a character with 1,000 HP wearing a level 10 gem worth 1,000 HP at that level, and 250 more for its rarity");
        var provider = Provider(HpOnly(1000), 8);
        provider.Setup(master => master.DefineValueOf(Defines.MemoryGemMaxLimitBreak)).Returns(4);
        provider.Setup(master => master.MemoryGemMaxLevelOf(3, 4)).Returns(10);
        provider.Setup(master => master.FindMemoryGem(700)).Returns(new MemoryGemMasterInfo(700, 3, 1, 0, 0, 0) { MasterMemoryGemStatusId = 701 });
        provider.Setup(master => master.FindMemoryGemStatus(701)).Returns(new MemoryGemStatusMasterInfo(701, HpOnly(100), HpOnly(1000)));
        provider.Setup(master => master.FindMemoryGemRarityStatus(3, 10)).Returns(HpOnly(250));
        var gem = new MemoryGemRecord("m1", 700, 0, 10, 0, "c1", false, Now);

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character(), [], gem, provider.Object);

        Then("I expect four tenths of 2,250");
        power.Should().Be(900);
    }

    [Fact(DisplayName = "Combat power calculator should add the HP of the equipment's sub options")]
    public void Test11()
    {
        Given("a character with 1,000 HP wearing a piece with a 200 HP sub option");
        var provider = Provider(HpOnly(1000), 8);
        provider.Setup(master => master.EquipmentSubOptionsOf(5)).Returns([new EquipmentSubOptionMasterInfo(900, 1, 1, 0, 0)]);
        var piece = Equipment(200, 0) with { SubOptions = [new EquipmentSubOption(900, 200, 0, true, false)] };

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character(), [piece], null, provider.Object);

        Then("I expect four tenths of 1,200");
        power.Should().Be(480);
    }

    private static Mock<IMasterDataProvider> Provider(CombatStats stats, int weaponType) =>
        Provider(new CharacterStatusMasterInfo(2, stats, stats, stats), weaponType);

    private static Mock<IMasterDataProvider> Provider(CharacterStatusMasterInfo status, int weaponType)
    {
        var provider = new Mock<IMasterDataProvider> { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
        provider.Setup(master => master.GetCharacter(1)).Returns(
            new CharacterMasterInfo(1, 5, 10) { MasterCharacterStatusId = 2 });
        provider.Setup(master => master.FindCharacterStatus(2)).Returns(status);
        provider.Setup(master => master.WeaponTypeOf(10)).Returns(weaponType);
        foreach (var (name, value) in Coefficients)
        {
            provider.Setup(master => master.DefineValueOf(name)).Returns(value);
        }

        return provider;
    }

    private static void SetUpLevels(Mock<IMasterDataProvider> provider)
    {
        provider.Setup(master => master.DefineValueOf(Defines.CharacterMaxRarity)).Returns(5);
        provider.Setup(master => master.DefineValueOf($"{Defines.CharacterMaxLevelOfRarity}5")).Returns(50);
        provider.Setup(master => master.DefineValueOf(Defines.CharacterMaxLimitBreak)).Returns(5);
        provider.Setup(master => master.DefineValueOf(Defines.CharacterLimitBreakUpLevel)).Returns(2);
    }

    private static CombatStats HpOnly(int hp) => new(hp, 0, 0, 0, 0, 0, 0);

    private static CharacterRecord Character() => new("c1", 1, 5, 1, 0, 10, Now);

    private static EquipmentRecord Equipment(long masterEquipmentId, long masterOptionId) =>
        new($"e{masterEquipmentId}", masterEquipmentId, 5, 20, 0, masterOptionId, [], "c1", false, Now);
}
