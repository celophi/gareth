using Gareth.Domain.Equipments;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.MasterData;
using Gareth.Infrastructure.Repositories.PlayerMapping;

namespace Gareth.Infrastructure.Tests.Providers.MasterData;

public class MissionDataTests
{
    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Player should clear every mission of the game's real tables that asks for several clears of a chapter, at the last clear and not before")]
    public void Test1()
    {
        Given("the game's extracted master data");
        var provider = ExtractedMasterData.Require();
        var missions = provider.Missions
            .Where(mission => mission.Type is MissionTypes.QuestChapterClear or MissionTypes.QuestChapterClearTimeRank)
            .Where(mission => mission.Goal > 1)
            .ToList();

        When("a player clears each mission's chapter at S rank as many times as the mission asks for");
        var clearedAt = missions.Select(mission => (mission.MasterMissionId, Clears: ClearsUntilCleared(mission, provider))).ToList();

        Then("I expect all 228 cleared, each at its own number of clears");
        clearedAt.Should().HaveCount(228);
        clearedAt.Should().Equal(missions.Select(mission => (mission.MasterMissionId, mission.Goal)));
    }

    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Player should find nine open cells on every bingo sheet of the game's real tables when the sheet opens")]
    public void Test2()
    {
        Given("the game's extracted master data");
        var provider = ExtractedMasterData.Require();

        When("a player who finished the earlier sheets of its group gets their missions as each sheet opens");
        var closedCells = provider.BingoSheets.SelectMany(sheet => ClosedCellsOf(sheet, provider)).ToList();

        Then("I expect no blank cell on any sheet");
        provider.BingoSheets.Should().NotBeEmpty().And.OnlyContain(sheet => sheet.Cells.Count == 9);
        closedCells.Should().BeEmpty();
    }

    private static int ClearsUntilCleared(MissionMasterInfo mission, MasterDataProvider provider)
    {
        var equipmentLotteryMock = new Mock<IEquipmentLotteryService>();
        equipmentLotteryMock
            .Setup(a => a.Roll(It.IsAny<Player>(), It.IsAny<QuestRewardMasterInfo>()))
            .Returns((Player _, QuestRewardMasterInfo lotteryReward) => new LotteryEquipmentRoll(lotteryReward, [], []));
        var openedAt = new DateTimeOffset(mission.Release.OpenAt ?? new DateTime(2022, 4, 27, 6, 0, 0), TimeSpan.Zero);
        var player = PlayerDataMapping.PlayerOf(new PlayerDataModel
        {
            Number = Defaults.AccountNumber,
            Missions = [new MissionDataModel { MasterMissionId = mission.UnlockingTriggerId, Count = 1, Status = (int)MissionStatus.Received }],
            BingoSheets = EarlierSheetsFinished(provider.BingoSheets.FirstOrDefault(sheet =>
                sheet.Cells.Any(cell => cell.MasterMissionId == mission.MasterMissionId)), provider),
        });

        return Enumerable.Range(1, mission.Goal).FirstOrDefault(_ =>
        {
            player.FinishQuest(new QuestPlay(mission.ConditionA, true, 1, [], [], []), provider, equipmentLotteryMock.Object, openedAt);

            return player.SettleMissions(provider, openedAt)
                .Contains(new MissionProgress(mission.MasterMissionId, mission.Goal, MissionStatus.Clear));
        });
    }

    private static List<BingoSheetDataModel> EarlierSheetsFinished(BingoSheetMasterInfo? sheet, MasterDataProvider provider) =>
    [
        .. provider.BingoSheets
            .Where(other => other.GroupId == sheet?.GroupId && other.Index < sheet.Index)
            .Select(other => new BingoSheetDataModel
            {
                MasterBingoMissionSheetId = other.MasterBingoMissionSheetId,
                LineCount = BingoSheetMasterInfo.LineCount,
            }),
    ];

    private static IEnumerable<string> ClosedCellsOf(BingoSheetMasterInfo sheet, MasterDataProvider provider)
    {
        var launch = new DateTime(2022, 4, 27, 6, 0, 0);
        var opensAt = new DateTimeOffset(sheet.Release.OpenAt is { } openAt && openAt > launch ? openAt : launch, TimeSpan.Zero);
        var player = PlayerDataMapping.PlayerOf(new PlayerDataModel
        {
            Number = Defaults.AccountNumber,
            BingoSheets = EarlierSheetsFinished(sheet, provider),
        });
        var open = player.RefreshMissions(provider, opensAt).Select(mission => mission.MasterMissionId).ToHashSet();

        return sheet.Cells
            .Where(cell => !open.Contains(cell.MasterMissionId))
            .Select(cell => $"sheet {sheet.MasterBingoMissionSheetId} cell {cell.Position}");
    }
}
