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
              {"MasterLotteryEquipmentId":2,"MasterLotteryEquipmentGroupId":520001002000,"Group":2,"LotteryEquipmentType":2,"MasterRewardId":0,"Rate":500},
              {"MasterLotteryEquipmentId":3,"MasterLotteryEquipmentGroupId":520001002001,"Group":1,"LotteryEquipmentType":1,"MasterRewardId":5,"Rate":1}
            ]
            """);

        When("I get the first equipment group");
        var rows = CreateProvider().LotteryEquipmentsOf(520001002000);

        Then("I expect both of its rows");
        rows.Should().Equal(
            new LotteryEquipmentMasterInfo(1, 1, 1, 411100003801, 10000),
            new LotteryEquipmentMasterInfo(2, 2, 2, 0, 500));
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
        provider.FindReward(411400000101).Should().BeNull();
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
