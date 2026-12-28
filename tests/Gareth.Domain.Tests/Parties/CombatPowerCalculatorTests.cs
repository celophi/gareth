using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Parties;
using Gareth.Domain.Providers.MasterData;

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

    [Theory(DisplayName = "Combat power calculator should give the same power the original game showed for ")]
    [InlineData("a level 56 sword fighter in the English power guide", 1669, 184, 535, 524, 253, 328, 58, 8, 3427)]
    [InlineData("a low level ally in the English power guide", 300, 118, 122, 110, 97, 91, 32, 8, 1118)]
    [InlineData("a level 57 spear fighter in the English power guide", 770, 176, 443, 333, 299, 340, 61, 10, 2779)]
    [InlineData("a glove fighter in the English power guide", 303, 120, 142, 114, 112, 103, 45, 5, 1249)]
    [InlineData("a knife fighter in the English power guide", 242, 138, 116, 101, 113, 96, 33, 7, 1164)]
    [InlineData("the spear fighter after mana board panels and a memory gem", 837, 200, 477, 359, 302, 366, 65, 10, 3004)]
    [InlineData("an awakened level 100 sword fighter in the Japanese awakening video", 1911, 263, 910, 746, 734, 570, 84, 8, 5378)]
    [InlineData("an awakened glove fighter on a Japanese message board", 1956, 263, 879, 763, 690, 552, 99, 5, 5389)]
    [InlineData("an awakened spear fighter on a Japanese message board", 1595, 272, 888, 675, 800, 640, 101, 8, 5402)]
    [InlineData("an awakened boomerang fighter on a Japanese message board", 1541, 298, 774, 517, 857, 535, 108, 2, 5098)]
    [InlineData("an awakened staff user on a Japanese message board", 1550, 307, 756, 534, 910, 675, 101, 9, 5344)]
    [InlineData("a second awakened boomerang fighter on a Japanese message board", 1325, 228, 584, 508, 603, 513, 89, 2, 4188)]
    [InlineData("an awakened one star spear fighter on a Japanese message board", 1240, 204, 560, 512, 560, 512, 81, 8, 3973)]
    [InlineData("an awakened staff user on a Japanese message board, without its +30 INT passive", 1302, 215, 498, 459, 588, 545, 84, 9, 3994)]
    public void Test1(
        string _, int hp, int mp, int phyAtk, int phyDef, int magAtk, int magDef, int luck, int weaponType, int originalPower)
    {
        Given("seven stats shown in the original game with no gear on, and the power it showed with them");
        var stats = new CombatStats(hp, mp, phyAtk, phyDef, magAtk, magDef, luck);
        var provider = Provider(stats, weaponType);
        var character = Character();

        When("I work out power with the original master-data coefficients");
        var power = CombatPowerCalculator.Calculate(character, [], null, provider.Object);

        Then("I expect the exact power the original game showed");
        power.Should().Be(originalPower);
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

    [Theory(DisplayName = "Combat power calculator should grow HP along the level curve, and keep it going past the highest level, for ")]
    [InlineData("level 1", 1, 400)]
    [InlineData("level 50, the highest before limit breaks", 50, 596)]
    [InlineData("level 60, the highest after five limit breaks", 60, 636)]
    [InlineData("a level above the highest after limit breaks", 70, 636)]
    public void Test6(string _, int level, long expected)
    {
        Given("a character from 1,000 HP at level 1 to 1,490 at level 50, 10 a level, with a limit break highest of 3,000 and HP weighted at 4,000 in 10,000");
        var provider = Provider(new CharacterStatusMasterInfo(2, HpOnly(1000), HpOnly(1490), HpOnly(3000)), 8);
        SetUpLevels(provider);

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character() with { Level = level }, [], null, provider.Object);

        Then("I expect four tenths of its HP on the level curve, which stops at level 60");
        power.Should().Be(expected);
    }

    [Fact(DisplayName = "Combat power calculator should give the power the original game showed for a level 99 sword fighter")]
    public void Test14()
    {
        Given("the level 99 sword fighter from the Japanese awakening video, limit break 6, every mana board panel and no gear");
        var provider = Provider(
            new CharacterStatusMasterInfo(
                2,
                new CombatStats(267, 152, 125, 104, 85, 64, 27),
                new CombatStats(864, 152, 405, 337, 276, 208, 27),
                new CombatStats(1066, 152, 500, 416, 340, 256, 27)),
            1);
        SetUpOriginalLevels(provider);
        var character = WithPanels(provider, Character() with { Level = 99, LimitBreakCount = 6 }, [738, 96, 360, 288, 360, 288, 54]);

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(character, [], null, provider.Object);

        Then("I expect the 5,080 the original game showed, not the 5,100 its limit break highest stats would give");
        power.Should().Be(5080);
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

    [Fact(DisplayName = "Combat power calculator should round each piece of gear down on its own")]
    public void Test12()
    {
        Given("a character with 1,150 HP wearing two pieces that each grant one percent more HP");
        var provider = Provider(HpOnly(1150), 8);
        provider.Setup(master => master.EquipmentSubOptionsOf(5)).Returns([new EquipmentSubOptionMasterInfo(901, 1, 2, 0, 0)]);
        var pieces = new List<EquipmentRecord>
        {
            Equipment(201, 0) with { SubOptions = [new EquipmentSubOption(901, 10_100, 0, true, false)] },
            Equipment(202, 0) with { SubOptions = [new EquipmentSubOption(901, 10_100, 0, true, false)] },
        };

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character(), pieces, null, provider.Object);

        Then("each piece adds 11 HP, not 11.5, so I expect four tenths of 1,172");
        power.Should().Be(468);
    }

    [Fact(DisplayName = "Combat power calculator should round each gear set up on its own")]
    public void Test17()
    {
        Given("a character with 1,001 HP wearing an armor set and an accessory set that each grant twenty percent more HP");
        var provider = Provider(HpOnly(1001), 8);
        for (var type = 1; type <= 6; type++)
        {
            var equipmentId = 200 + type;
            provider.Setup(master => master.FindEquipment(equipmentId)).Returns(
                new EquipmentMasterInfo(equipmentId, type) { MasterEquipmentSeriesId = type <= 3 ? 500 : 501 });
        }

        provider.Setup(master => master.FindEquipmentSeries(500)).Returns(new EquipmentSeriesMasterInfo(500, 1, 1, 2, 12_000, 0));
        provider.Setup(master => master.FindEquipmentSeries(501)).Returns(new EquipmentSeriesMasterInfo(501, 1, 1, 2, 12_000, 0));
        var pieces = Enumerable.Range(1, 6).Select(type => Equipment(200 + type, 0)).ToList();

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character(), pieces, null, provider.Object);

        Then("each set adds 201 HP, not 401 between them, so I expect four tenths of 1,403");
        power.Should().Be(561);
    }

    [Fact(DisplayName = "Combat power calculator should give the power the original game showed for a fully geared spear fighter")]
    public void Test13()
    {
        Given("the spear fighter from the English power guide with its gem, two full gear sets and the gear's options from the video");
        var provider = Provider(new CombatStats(837, 200, 477, 359, 302, 366, 65), 10);
        provider.Setup(master => master.EquipmentSubOptionsOf(5)).Returns(
            [.. Enumerable.Range(1, 7).Select(type => new EquipmentSubOptionMasterInfo(900 + type, type, 1, 0, 0)),
                new EquipmentSubOptionMasterInfo(922, 3, 2, 0, 0)]);
        for (var type = 1; type <= 6; type++)
        {
            var equipmentType = type;
            provider.Setup(master => master.FindEquipment(200 + equipmentType)).Returns(
                new EquipmentMasterInfo(200 + equipmentType, equipmentType) { MasterEquipmentSeriesId = equipmentType <= 3 ? 500 : 600 });
        }

        provider.Setup(master => master.FindEquipmentSeries(500)).Returns(new EquipmentSeriesMasterInfo(500, 1, 4, 2, 12_000, 0));
        provider.Setup(master => master.FindEquipmentSeries(600)).Returns(new EquipmentSeriesMasterInfo(600, 1, 1, 2, 12_000, 0));
        var gear = new List<EquipmentRecord>
        {
            Geared(201, (901, 127), (922, 10_120), (903, 6)),
            Geared(202, (904, 28), (906, 9)),
            Geared(203, (906, 28), (901, 32)),
            Geared(204, (903, 17), (904, 10), (905, 8)),
            Geared(205, (922, 10_270), (907, 12)),
            Geared(206, (901, 74), (907, 11), (904, 10)),
        };

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(Character(), gear, null, provider.Object);

        Then("I expect the 3,524 the original game showed");
        power.Should().Be(3524);
    }

    [Theory(DisplayName = "Combat power calculator should give the power the original game showed for the fully geared spear fighter at ")]
    [InlineData("level 82", 82, 7219)]
    [InlineData("level 87", 87, 7308)]
    public void Test15(string _, int level, long originalPower)
    {
        Given("the spear fighter from the Japanese power 7000 video, limit break 3, its mana board panels and gem, and six pieces in two HP sets");
        var provider = Provider(
            new CharacterStatusMasterInfo(
                2,
                new CombatStats(195, 160, 120, 88, 100, 80, 43),
                new CombatStats(631, 160, 389, 285, 324, 259, 43),
                new CombatStats(779, 160, 480, 352, 400, 320, 43)),
            8);
        SetUpOriginalLevels(provider);
        var character = WithPanels(provider, Character() with { Level = level, LimitBreakCount = 3 }, [902, 80, 589, 352, 574, 340, 42]);
        provider.Setup(master => master.EquipmentSubOptionsOf(5)).Returns(
            [.. Enumerable.Range(1, 7).SelectMany(type => new[]
            {
                new EquipmentSubOptionMasterInfo(900 + type, type, 1, 0, 0),
                new EquipmentSubOptionMasterInfo(910 + type, type, 2, 0, 0),
            })]);
        for (var type = 1; type <= 6; type++)
        {
            var equipmentType = type;
            provider.Setup(master => master.FindEquipment(200 + equipmentType)).Returns(
                new EquipmentMasterInfo(200 + equipmentType, equipmentType) { MasterEquipmentSeriesId = equipmentType <= 3 ? 500 : 600 });
        }

        provider.Setup(master => master.FindEquipmentSeries(500)).Returns(new EquipmentSeriesMasterInfo(500, 1, 1, 2, 12_000, 0));
        provider.Setup(master => master.FindEquipmentSeries(600)).Returns(new EquipmentSeriesMasterInfo(600, 1, 1, 2, 12_000, 0));
        var gear = new List<EquipmentRecord>
        {
            Geared(201, (901, 219), (903, 18), (907, 20), (905, 20), (914, 10_340)),
            Geared(202, (904, 79), (903, 10), (902, 18), (911, 10_650), (913, 10_170)),
            Geared(203, (906, 79), (901, 88), (907, 15), (916, 10_330), (914, 10_720)),
            Geared(204, (903, 49), (905, 16), (907, 15), (901, 127), (914, 10_340)),
            Geared(205, (901, 219), (907, 33), (911, 10_370), (913, 10_150), (916, 10_830)),
            Geared(206, (904, 17), (905, 10), (902, 18), (903, 17), (913, 10_800)),
        };

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(character, gear, null, provider.Object);

        Then("I expect the power the original game showed");
        power.Should().Be(originalPower);
    }

    [Fact(DisplayName = "Combat power calculator should give the power the original game showed for a level 91 sword fighter")]
    public void Test16()
    {
        Given("the level 91 sword fighter from the French video, limit break 4, twelve panels a stat, a level 1 HP and luck gem and no gear");
        var provider = Provider(
            new CharacterStatusMasterInfo(
                2,
                new CombatStats(267, 152, 125, 104, 85, 64, 27),
                new CombatStats(864, 152, 405, 337, 276, 208, 27),
                new CombatStats(1066, 152, 500, 416, 340, 256, 27)),
            1);
        SetUpOriginalLevels(provider);
        var character = WithPanels(provider, Character() with { Level = 91, LimitBreakCount = 4 }, [723, 88, 330, 264, 330, 264, 61]);

        When("I work out its power");
        var power = CombatPowerCalculator.Calculate(character, [], null, provider.Object);

        Then("I expect the 4,832 the original game showed, not the 4,842 the client's limit break curve would give");
        power.Should().Be(4832);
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

    private static void SetUpOriginalLevels(Mock<IMasterDataProvider> provider)
    {
        provider.Setup(master => master.DefineValueOf(Defines.CharacterMaxRarity)).Returns(5);
        provider.Setup(master => master.DefineValueOf($"{Defines.CharacterMaxLevelOfRarity}5")).Returns(75);
        provider.Setup(master => master.DefineValueOf(Defines.CharacterMaxLimitBreak)).Returns(6);
        provider.Setup(master => master.DefineValueOf(Defines.CharacterLimitBreakUpLevel)).Returns(4);
    }

    private static CharacterRecord WithPanels(Mock<IMasterDataProvider> provider, CharacterRecord character, int[] values)
    {
        provider.Setup(master => master.ManaBoardPanelsOf(1)).Returns(
            [.. values.Select((value, index) => new ManaBoardPanelMasterInfo(80 + index, 1, 1, 1, index + 1, [], RewardValue: value, RewardType: index + 1))]);
        return character with { ManaBoardPanelIds = [.. Enumerable.Range(80, values.Length).Select(id => (long)id)] };
    }

    private static CombatStats HpOnly(int hp) => new(hp, 0, 0, 0, 0, 0, 0);

    private static CharacterRecord Character() => new("c1", 1, 5, 1, 0, 10, Now);

    private static EquipmentRecord Geared(long masterEquipmentId, params (long OptionId, int Value)[] options) =>
        Equipment(masterEquipmentId, 0) with
        {
            SubOptions = [.. options.Select(option => new EquipmentSubOption(option.OptionId, option.Value, 0, true, false))],
        };

    private static EquipmentRecord Equipment(long masterEquipmentId, long masterOptionId) =>
        new($"e{masterEquipmentId}", masterEquipmentId, 5, 20, 0, masterOptionId, [], "c1", false, Now);
}
