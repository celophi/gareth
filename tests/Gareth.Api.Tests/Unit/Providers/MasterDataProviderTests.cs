using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.MasterData;

namespace Gareth.Api.Tests.Unit.Providers;

public sealed class MasterDataProviderTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"gareth-master-{Guid.NewGuid():N}");

    public MasterDataProviderTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact(DisplayName = "Master data provider should read a quest chapter's episode, stamina, rewards and reward groups")]
    public void Test1()
    {
        Given("a quest chapter table with two chapters and fields the provider ignores");
        WriteTable("MasterQuestChapter", """
            [
              {"ReleaseLabel":"release.initial","MasterQuestChapterId":11,"MasterQuestEpisodeId":1,"ConsumeStamina":7,"RewardUserExp":8,"RewardUnitExp":21,"RewardGold":700,"FirstClearMasterRewardGroupId":40,"ClearMasterRewardGroupId":30},
              {"MasterQuestChapterId":12,"MasterQuestEpisodeId":1}
            ]
            """);

        When("I get the first chapter");
        var chapter = CreateProvider().GetQuestChapter(11);

        Then("I expect every field the server uses");
        chapter.Should().Be(new QuestChapterMasterInfo(11, 1, 7, 8, 21, 700, 40, 30));
    }

    [Fact(DisplayName = "Master data provider should return a chapter with no episode, cost or rewards when the chapter is unknown")]
    public void Test2()
    {
        Given("an empty quest chapter table");
        WriteTable("MasterQuestChapter", "[]");

        When("I get a chapter that is not in it");
        var chapter = CreateProvider().GetQuestChapter(99);

        Then("I expect an empty chapter with the requested id");
        chapter.Should().Be(new QuestChapterMasterInfo(99, 0, 0, 0, 0, 0, 0, 0));
    }

    [Fact(DisplayName = "Master data provider should read a character's rarity and weapon, and default an unknown character to rarity three with no weapon")]
    public void Test3()
    {
        Given("a character table with one character");
        WriteTable("MasterCharacter", """[{"MasterCharacterId":600210305001,"Rarity":4,"MasterWeaponId":3201000021}]""");
        var provider = CreateProvider();

        When("I get the known and an unknown character");
        var known = provider.GetCharacter(600210305001);
        var unknown = provider.GetCharacter(600299999001);

        Then("I expect the stored character and the default");
        known.Should().Be(new CharacterMasterInfo(600210305001, 4, 3201000021));
        unknown.Should().Be(new CharacterMasterInfo(600299999001, 3, 0));
    }

    [Fact(DisplayName = "Master data provider should find a lottery by id and return null for an unknown lottery")]
    public void Test4()
    {
        Given("a lottery table with one lottery");
        WriteTable("MasterLottery", """[{"MasterLotteryId":6002000101,"MasterLotteryShopId":6001000001,"MasterLotteryRateGroupId":2,"RewardCount":1,"GemCost":300,"TicketCost":1,"LimitDrawCount":1}]""");
        var provider = CreateProvider();

        When("I find the known and an unknown lottery");
        var known = provider.FindLottery(6002000101);
        var unknown = provider.FindLottery(123);

        Then("I expect the stored lottery and null");
        known.Should().Be(new LotteryMasterInfo(6002000101, 6001000001, 2, 1, 300, 1, 1));
        unknown.Should().BeNull();
    }

    [Fact(DisplayName = "Master data provider should group lottery rates and rewards by their group id, in table order")]
    public void Test5()
    {
        Given("rate and reward tables with two groups each");
        WriteTable("MasterLotteryRate", """
            [
              {"MasterLotteryRateGroupId":2,"MasterLotteryRewardGroupId":7,"Rate":9000},
              {"MasterLotteryRateGroupId":3,"MasterLotteryRewardGroupId":8,"Rate":10000},
              {"MasterLotteryRateGroupId":2,"MasterLotteryRewardGroupId":9,"Rate":1000}
            ]
            """);
        WriteTable("MasterLotteryReward", """
            [
              {"MasterLotteryRewardId":1,"MasterLotteryRewardGroupId":7,"LotteryRewardType":3,"LotteryRewardId":600210201001},
              {"MasterLotteryRewardId":2,"MasterLotteryRewardGroupId":8,"LotteryRewardType":2,"LotteryRewardId":5},
              {"MasterLotteryRewardId":3,"MasterLotteryRewardGroupId":7,"LotteryRewardType":3,"LotteryRewardId":600210202001}
            ]
            """);
        var provider = CreateProvider();

        When("I get rate group two and reward group seven");
        var rateGroups = provider.RateGroupsOf(2);
        var rewards = provider.RewardsOf(7);

        Then("I expect only the rows of those groups");
        rateGroups.Should().Equal(new LotteryRateGroup(7, 9000), new LotteryRateGroup(9, 1000));
        rewards.Should().Equal(
            new LotteryRewardMasterInfo(1, 3, 600210201001),
            new LotteryRewardMasterInfo(3, 3, 600210202001));
    }

    [Fact(DisplayName = "Master data provider should group quest rewards by group and find any reward by its own id")]
    public void Test6()
    {
        Given("a reward table with rows in two groups");
        WriteTable("MasterReward", """
            [
              {"MasterRewardId":411300200001,"MasterRewardGroupId":420013002000,"RewardType":6,"RewardItemId":520001002000,"Quantity":1},
              {"MasterRewardId":411400000101,"MasterRewardGroupId":420014000001,"RewardType":1,"RewardItemId":0,"Quantity":10}
            ]
            """);
        var provider = CreateProvider();

        When("I get a group and find a reward from the other group");
        var group = provider.QuestRewardsOf(420013002000);
        var found = provider.FindReward(411400000101);

        Then("I expect the group's row and the found reward");
        group.Should().Equal(new QuestRewardMasterInfo(411300200001, 420013002000, 6, 520001002000, 1));
        found.Should().Be(new QuestRewardMasterInfo(411400000101, 420014000001, 1, 0, 10));
    }

    [Fact(DisplayName = "Master data provider should group lottery equipment rows by their equipment group, keeping each row's draw group")]
    public void Test7()
    {
        Given("a lottery equipment table with two equipment groups");
        WriteTable("MasterLotteryEquipment", """
            [
              {"MasterLotteryEquipmentId":1,"MasterLotteryEquipmentGroupId":520001002000,"Group":1,"LotteryEquipmentType":1,"MasterRewardId":411100003801,"Rate":10000},
              {"MasterLotteryEquipmentId":2,"MasterLotteryEquipmentGroupId":520001002000,"Group":2,"LotteryEquipmentType":2,"MasterLotteryEquipmentSeriesGroupId":540000000001,"Rarity":3,"IsHead":true,"IsRing":true,"MasterRewardId":0,"Rate":500},
              {"MasterLotteryEquipmentId":3,"MasterLotteryEquipmentGroupId":520001002001,"Group":1,"LotteryEquipmentType":1,"MasterRewardId":5,"Rate":1}
            ]
            """);

        When("I get the first equipment group");
        var rows = CreateProvider().LotteryEquipmentsOf(520001002000);

        Then("I expect both of its rows");
        rows.Should().Equal(
            new LotteryEquipmentMasterInfo(1, 1, 1, 0, 0, EquipmentTypes.None, 411100003801, 10000),
            new LotteryEquipmentMasterInfo(2, 2, 2, 540000000001, 3, EquipmentTypes.Head | EquipmentTypes.Ring, 0, 500));
    }

    [Theory(DisplayName = "Master data provider should read the kinds of equipment a row allows when it is marked ")]
    [InlineData("IsAll", EquipmentTypes.All)]
    [InlineData("IsHead", EquipmentTypes.Head)]
    [InlineData("IsBody", EquipmentTypes.Body)]
    [InlineData("IsArm", EquipmentTypes.Arm)]
    [InlineData("IsNecklace", EquipmentTypes.Necklace)]
    [InlineData("IsRing", EquipmentTypes.Ring)]
    [InlineData("IsSpecial", EquipmentTypes.Special)]
    public void Test11(string mark, EquipmentTypes expected)
    {
        Given("a lottery equipment row with that mark");
        WriteTable("MasterLotteryEquipment", $$"""[{"MasterLotteryEquipmentId":1,"MasterLotteryEquipmentGroupId":5,"{{mark}}":true}]""");

        When("I get the row");
        var row = CreateProvider().LotteryEquipmentsOf(5).Single();

        Then("I expect those kinds");
        row.AllowedTypes.Should().Be(expected);
    }

    [Fact(DisplayName = "Master data provider should find the equipment of every series in a lottery's series group")]
    public void Test12()
    {
        Given("a group of two series, one of which has no equipment, and a series outside it");
        WriteTable("MasterLotteryEquipmentSeries", """
            [
              {"MasterLotteryEquipmentSeriesGroupId":540,"MasterEquipmentSeriesId":1},
              {"MasterLotteryEquipmentSeriesGroupId":540,"MasterEquipmentSeriesId":2},
              {"MasterLotteryEquipmentSeriesGroupId":541,"MasterEquipmentSeriesId":3}
            ]
            """);
        WriteTable("MasterEquipment", """
            [
              {"MasterEquipmentId":11,"MasterEquipmentSeriesId":1,"EquipmentType":1},
              {"MasterEquipmentId":12,"MasterEquipmentSeriesId":1,"EquipmentType":2},
              {"MasterEquipmentId":31,"MasterEquipmentSeriesId":3,"EquipmentType":1}
            ]
            """);

        When("I get the group's equipment");
        var equipments = CreateProvider().EquipmentsOf(540);

        Then("I expect the first series' pieces");
        equipments.Should().Equal(new EquipmentMasterInfo(11, 1), new EquipmentMasterInfo(12, 2));
    }

    [Fact(DisplayName = "Master data provider should group main options by kind of equipment, and sub options and their rates by rarity")]
    public void Test13()
    {
        Given("the three tables");
        WriteTable("MasterEquipmentMainOption", """[{"MasterEquipmentMainOptionId":3004010101,"EquipmentType":1,"EfficacyType":4,"EfficacyValueType":2,"EnableDuplicatedWithSubOption":true}]""");
        WriteTable("MasterEquipmentSubOption", """[{"MasterEquipmentSubOptionId":3006010101,"Rarity":1,"EfficacyType":5,"EfficacyValueType":1,"MinValue":19,"MaxValue":26}]""");
        WriteTable("MasterEquipmentSubOptionRate", """[{"MasterEquipmentSubOptionRateId":3007000100,"Rarity":1,"OpenCount":2,"Rate":5000}]""");

        When("I create the provider");
        var provider = CreateProvider();

        Then("I expect each row under its key");
        provider.EquipmentMainOptionsOf(1).Should().Equal(new EquipmentMainOptionMasterInfo(3004010101, 4, 2, true));
        provider.EquipmentSubOptionsOf(1).Should().Equal(new EquipmentSubOptionMasterInfo(3006010101, 5, 1, 19, 26));
        provider.EquipmentSubOptionRatesOf(1).Should().Equal(new EquipmentSubOptionRateMasterInfo(2, 5000));
    }

    [Fact(DisplayName = "Master data provider should find the rewards of a tutorial, and none when it gives none")]
    public void Test14()
    {
        Given("a tutorial with a reward and one without");
        WriteTable("MasterTutorial", """[{"MasterTutorialId":1,"MasterRewardGroupId":42},{"MasterTutorialId":2,"MasterRewardGroupId":0}]""");
        WriteTable("MasterReward", """[{"MasterRewardId":5,"MasterRewardGroupId":42,"RewardType":2,"RewardItemId":1050001,"Quantity":36}]""");

        When("I create the provider");
        var provider = CreateProvider();

        Then("I expect the reward for the first tutorial only");
        provider.TutorialRewardsOf(1).Should().Equal(new QuestRewardMasterInfo(5, 42, 2, 1050001, 36));
        provider.TutorialRewardsOf(2).Should().BeEmpty();
        provider.TutorialRewardsOf(3).Should().BeEmpty();
    }

    [Fact(DisplayName = "Master data provider should find the mana board panels of a character with the crystals of its element, and none when the character has no board")]
    public void Test21()
    {
        Given("two characters of different elements on one board, one character without a board, and a panel listing the common placeholders");
        WriteTable("MasterCharacter", """[{"MasterCharacterId":600211101001,"MasterManaBoardId":71000051010,"Attribute":6},{"MasterCharacterId":600210305001,"MasterManaBoardId":71000051010,"Attribute":5},{"MasterCharacterId":2,"MasterManaBoardId":0}]""");
        WriteTable("MasterManaBoard", """[{"MasterManaBoardId":71000051010,"MasterManaBoardPanelGroupId":5110}]""");
        WriteTable("MasterManaBoardPanel", """[{"MasterManaBoardPanelId":72051101101,"MasterManaBoardPanelGroupId":5110,"RequiredRarity":1,"RequiredLevel":20,"StatusType":1,"SortOrder":1,"RequiredItemId1":1044001,"RequiredItemAmount1":9,"RequiredItemId2":1044002,"RequiredItemAmount2":2,"RequiredItemId3":1044003,"RequiredItemAmount3":3,"RequiredItemId4":0,"RequiredItemAmount4":1}]""");

        When("I create the provider");
        var provider = CreateProvider();

        Then("I expect each character's own element crystals, the common material for the fourth slot, and nothing for the character without a board");
        provider.ManaBoardPanelsOf(600211101001).Should().BeEquivalentTo(
            [new ManaBoardPanelMasterInfo(72051101101, 1, 20, 1, 1, [new(1046001, 9), new(1046002, 2), new(1046003, 3), new(1049000, 1)])]);
        provider.ManaBoardPanelsOf(600210305001).Should().BeEquivalentTo(
            [new ManaBoardPanelMasterInfo(72051101101, 1, 20, 1, 1, [new(1045001, 9), new(1045002, 2), new(1045003, 3), new(1049000, 1)])]);
        provider.ManaBoardPanelsOf(2).Should().BeEmpty();
        provider.ManaBoardPanelsOf(3).Should().BeEmpty();
    }

    [Fact(DisplayName = "Master data provider should find the treasure chests of a quest, and none when it has none")]
    public void Test20()
    {
        Given("a quest with two treasure chests");
        WriteTable("MasterTreasureChest", """[{"MasterTreasureChestId":261000110501,"MasterQuestChapterId":210010001105,"MasterRewardGroupId":7},{"MasterTreasureChestId":261000110502,"MasterQuestChapterId":210010001105,"MasterRewardGroupId":8}]""");

        When("I create the provider");
        var provider = CreateProvider();

        Then("I expect the two for that quest only");
        provider.TreasureChestsOf(210010001105).Should().Equal(
            new TreasureChestMasterInfo(261000110501, 7), new TreasureChestMasterInfo(261000110502, 8));
        provider.TreasureChestsOf(210010001106).Should().BeEmpty();
    }

    [Fact(DisplayName = "Master data provider should group enemy drops by their drop group in table order, and find a drop by its own id")]
    public void Test22()
    {
        Given("two drops of one group and one of another");
        WriteTable("MasterQuestDrop", """[{"ReleaseLabel":"","MasterQuestDropId":2017000101,"MasterQuestDropGroupId":2017000,"Group":1,"Rate":2000,"MasterRewardGroupId":41},{"ReleaseLabel":"","MasterQuestDropId":2017002001,"MasterQuestDropGroupId":2017002,"Group":1,"Rate":10000,"MasterRewardGroupId":43},{"ReleaseLabel":"","MasterQuestDropId":2017000201,"MasterQuestDropGroupId":2017000,"Group":2,"Rate":500,"MasterRewardGroupId":42}]""");

        When("I create the provider");
        var provider = CreateProvider();

        Then("I expect each group's drops in table order, each drop by its id, and nothing for an unknown group or id");
        provider.QuestDropsOf(2017000).Should().Equal(
            new QuestDropMasterInfo(2017000101, 2017000, 1, 2000, 41), new QuestDropMasterInfo(2017000201, 2017000, 2, 500, 42));
        provider.QuestDropsOf(2017002).Should().Equal(new QuestDropMasterInfo(2017002001, 2017002, 1, 10000, 43));
        provider.FindQuestDrop(2017000201).Should().Be(new QuestDropMasterInfo(2017000201, 2017000, 2, 500, 42));
        provider.QuestDropsOf(2017001).Should().BeEmpty();
        provider.FindQuestDrop(1).Should().BeNull();
    }

    [Fact(DisplayName = "Master data provider should read the equipment levels, the stones' experience, the sale prices and the defines")]
    public void Test15()
    {
        Given("the four tables, with a define that is larger than a whole number of 32 bits");
        WriteTable("MasterEquipmentLevel", """[{"MasterEquipmentLevelId":3003001004,"Level":4,"RequiredExp":360,"IsGrowSuboption":1,"Price":360,"RefineCost":4}]""");
        WriteTable("MasterEquipmentExpItem", """[{"MasterEquipmentExpItemId":1050001,"EfficacyValueType":1,"Value":10,"Price":200}]""");
        WriteTable("MasterEquipmentSellPrice", """[{"MasterEquipmentSellPriceId":3008000002,"Rarity":2,"Price":200,"BaseExp":60}]""");
        WriteTable("MasterDefineValue", """[{"MasterDefineValueId":1,"DefineName":"equipment.max_level_rarity_2","Value":8},{"MasterDefineValueId":2,"DefineName":"character.evolve_master_identity_id","Value":600100070001}]""");
        WriteTable("MasterEquipmentMainOption", """[{"MasterEquipmentMainOptionId":3004010101,"EquipmentType":1,"EfficacyType":4,"EfficacyValueType":2,"EnableDuplicatedWithSubOption":true}]""");

        When("I create the provider");
        var provider = CreateProvider();

        Then("I expect each row");
        provider.EquipmentLevels.Should().Equal(new EquipmentLevelMasterInfo(4, 360, true, 360, 4));
        provider.EquipmentExpItems.Should().Equal(new EquipmentExpItemMasterInfo(1050001, 10));
        provider.FindEquipmentSellPrice(2).Should().Be(new EquipmentSellPriceMasterInfo(2, 200, 60));
        provider.DefineValueOf("equipment.max_level_rarity_2").Should().Be(8);
        provider.DefineValueOf("character.evolve_master_identity_id").Should().Be(600100070001);

        Then("I expect the main option under its own id, and none under another");
        provider.FindEquipmentMainOption(3004010101).Should().Be(new EquipmentMainOptionMasterInfo(3004010101, 4, 2, true));
        provider.FindEquipmentMainOption(1).Should().BeNull();
    }

    [Fact(DisplayName = "Master data provider should find an item's price in the table of its kind, and zero when no table has it")]
    public void Test16()
    {
        Given("two of the item tables");
        WriteTable("MasterManaBoardItem", """[{"MasterManaBoardItemId":1044001,"Price":50}]""");
        WriteTable("MasterStaminaItem", """[{"MasterStaminaItemId":1061001,"Price":1000},{"MasterStaminaItemId":1061002,"Price":3000}]""");

        When("I create the provider");
        var provider = CreateProvider();

        Then("I expect the prices");
        provider.ItemPriceOf(1044001).Should().Be(50);
        provider.ItemPriceOf(1061002).Should().Be(3000);
        provider.ItemPriceOf(1080002).Should().Be(0);
    }

    [Fact(DisplayName = "Master data provider should read a weapon's type and default an unknown weapon to the lance")]
    public void Test8()
    {
        Given("a weapon table with one knife");
        WriteTable("MasterWeapon", """[{"MasterWeaponId":3201000021,"WeaponType":7}]""");
        var provider = CreateProvider();

        When("I get the type of the knife and of an unknown weapon");
        var knife = provider.WeaponTypeOf(3201000021);
        var unknown = provider.WeaponTypeOf(1);

        Then("I expect the knife's type and the lance");
        knife.Should().Be(7);
        unknown.Should().Be(8);
    }

    [Fact(DisplayName = "Master data provider should answer empty results when the master data directory has no tables")]
    public void Test9()
    {
        When("I create the provider over an empty directory");
        var provider = CreateProvider();

        Then("I expect no lottery, no groups and no reward");
        provider.FindLottery(6002000101).Should().BeNull();
        provider.RateGroupsOf(2).Should().BeEmpty();
        provider.RewardsOf(7).Should().BeEmpty();
        provider.QuestRewardsOf(420013002000).Should().BeEmpty();
        provider.LotteryEquipmentsOf(520001002000).Should().BeEmpty();
        provider.EquipmentsOf(540000000001).Should().BeEmpty();
        provider.EquipmentMainOptionsOf(1).Should().BeEmpty();
        provider.EquipmentSubOptionsOf(1).Should().BeEmpty();
        provider.EquipmentSubOptionRatesOf(1).Should().BeEmpty();
        provider.EquipmentLevels.Should().BeEmpty();
        provider.EquipmentExpItems.Should().BeEmpty();
        provider.FindEquipmentSellPrice(1).Should().BeNull();
        provider.DefineValueOf("EQUIPMENT_MAX_SUBOPTION_COUNT").Should().Be(0);
        provider.FindReward(411400000101).Should().BeNull();
        provider.QuestDropsOf(2017002).Should().BeEmpty();
        provider.FindQuestDrop(2017002001).Should().BeNull();
    }

    [Fact(DisplayName = "Master data provider should read the game's real tables for the first story chapters and the tutorial lottery")]
    public void Test10()
    {
        Given("the game's extracted master data");
        var directory = RepositoryMasterDirectory();
        Assert.SkipUnless(Directory.Exists(directory), $"The extracted master data is not at {directory}.");

        When("I create the provider over it");
        var provider = new MasterDataProvider(new MasterDataOptions { Directory = directory });

        Then("I expect chapter 210010002101 with its rewards and a lottery equipment reward");
        provider.GetQuestChapter(210010002101).Should()
            .Be(new QuestChapterMasterInfo(210010002101, 200000010002, 7, 8, 21, 700, 420014000001, 420013002000));
        provider.QuestRewardsOf(420013002000).Should().ContainSingle(reward => reward.IsLotteryEquipment);
        provider.LotteryEquipmentsOf(520001002000).Should().NotBeEmpty();

        Then("I expect the tutorial lottery to draw from one rate group of twelve characters");
        var tutorial = provider.FindLottery(6002000101)!;
        tutorial.LimitDrawCount.Should().Be(1);
        var rewards = provider.RateGroupsOf(tutorial.MasterLotteryRateGroupId)
            .SelectMany(group => provider.RewardsOf(group.MasterLotteryRewardGroupId)).ToList();
        rewards.Should().HaveCount(12).And.OnlyContain(reward => reward.IsCharacter);

        Then("I expect the companion's rarity, weapon and weapon type");
        provider.GetCharacter(600210305001).Should().Be(new CharacterMasterInfo(600210305001, 3, 3201000021));
        provider.WeaponTypeOf(3201000021).Should().Be(7);
    }

    #region Helpers

    private MasterDataProvider CreateProvider() => new(new MasterDataOptions { Directory = _directory });

    private void WriteTable(string table, string json) => File.WriteAllText(Path.Combine(_directory, $"{table}.json"), json);

    private static string RepositoryMasterDirectory() =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "server", "master"));

    #endregion
}
