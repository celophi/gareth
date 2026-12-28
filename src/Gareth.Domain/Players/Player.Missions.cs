using Gareth.Domain.Equipments;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    private const long NewbieBingoLoginFourteenDaysId = 8001050065;
    private const long NewbieBingoLoginThirtyDaysId = 8001050075;

    public const long MissionPointId = MissionLog.MissionPointId;

    public IReadOnlyCollection<MissionRecord> MissionRecords => _missionLog.Records;

    public IReadOnlyList<BingoSheetRecord> BingoSheets => _missionLog.Sheets;

    public DateTimeOffset? MissionsSeenAt => _missionLog.LastSeenAt;

    public bool HasMissionsToSettle => _missionsDue;

    public IReadOnlyList<MissionProgress> SettleMissions(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (!_missionsDue)
        {
            return [];
        }

        IReadOnlyList<MissionCount> counts = [.. _missionCounts];
        _missionCounts.Clear();
        _missionsDue = false;

        return TrackMissions(counts, masterDataProvider, now);
    }

    public IReadOnlyList<MissionProgress> TalkAtHome(IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        TrackMissions([new MissionCount(MissionTypes.TalkAtHome, 1)], masterDataProvider, now);

    public IReadOnlyList<MissionProgress> OpenEmailRegistration(IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        TrackMissions([new MissionCount(MissionTypes.EmailRegistration, 1)], masterDataProvider, now);

    public IReadOnlyList<MissionProgress> RefreshMissions(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        TrackMissions([], masterDataProvider, now);

        return [.. AvailableMissions(masterDataProvider, now).Select(mission => _missionLog.StateOf(mission).ToProgress(mission.Goal))];
    }

    public MissionReceipt ReceiveMissions(IReadOnlyCollection<long> masterMissionIds, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        TrackMissions([], masterDataProvider, now);
        var available = AvailableMissions(masterDataProvider, now).ToDictionary(mission => mission.MasterMissionId);
        var received = masterMissionIds.Distinct()
            .Select(available.GetValueOrDefault)
            .OfType<MissionMasterInfo>()
            .Where(_missionLog.Receive)
            .ToList();

        var (points, levelRewards) = AddMissionPoints(received, masterDataProvider);
        var granted = GrantMissionRewards(
            [
                .. received.SelectMany(mission => masterDataProvider.QuestRewardsOf(mission.MasterRewardGroupId)
                    .Select(reward => (reward, GiftReasons.OfMission(mission)))),
                .. levelRewards.Select(reward => (reward, GiftReasons.MissionPoints)),
            ],
            masterDataProvider,
            now);
        OpenChainedMissions(received, masterDataProvider, now);

        return new MissionReceipt(
            TrackMissions([], masterDataProvider, now),
            [.. points, .. granted.Points.Where(point => point.MasterId != MissionPointId)],
            granted);
    }

    public BingoReceipt ReceiveBingoSheet(long masterBingoMissionSheetId, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var sheet = masterDataProvider.BingoSheets.FirstOrDefault(sheet => sheet.MasterBingoMissionSheetId == masterBingoMissionSheetId)
            ?? throw new GameException(GameErrorType.BingoSheetNotFound, $"Bingo sheet {masterBingoMissionSheetId} does not exist.");
        TrackMissions([], masterDataProvider, now);

        var cells = sheet.Cells
            .Select(cell => (cell.Position, Mission: masterDataProvider.FindMission(cell.MasterMissionId)))
            .Where(cell => cell.Mission is not null && IsAvailable(cell.Mission, masterDataProvider, now))
            .ToList();
        var received = cells.Where(cell => _missionLog.Receive(cell.Mission!)).Select(cell => cell.Mission!).ToList();
        var lines = BingoLines.CountOf(cells.Where(cell => _missionLog.IsReceived(cell.Mission!.MasterMissionId)).Select(cell => cell.Position).ToHashSet());
        var drawn = _missionLog.LinesOf(sheet.MasterBingoMissionSheetId);
        var completes = lines >= BingoSheetMasterInfo.LineCount && drawn < BingoSheetMasterInfo.LineCount;
        long[] sheetRewardGroups =
        [
            .. Enumerable.Range(drawn + 1, Math.Max(0, lines - drawn)).Select(sheet.LineRewardGroupIdOf),
            .. completes ? [sheet.CompleteRewardGroupId] : Array.Empty<long>(),
        ];
        if (lines > drawn)
        {
            _missionLog.DrawLines(sheet.MasterBingoMissionSheetId, lines);
        }

        var (points, levelRewards) = AddMissionPoints(received, masterDataProvider);
        var missionRewards = GrantMissionRewards(
            [
                .. received.SelectMany(mission => masterDataProvider.QuestRewardsOf(mission.MasterRewardGroupId)
                    .Select(reward => (reward, GiftReasons.OfMission(mission)))),
            ],
            masterDataProvider,
            now);
        var sheetRewards = GrantMissionRewards(
            [
                .. sheetRewardGroups.SelectMany(masterDataProvider.QuestRewardsOf).Select(reward => (reward, GiftReasons.BingoMission)),
                .. levelRewards.Select(reward => (reward, GiftReasons.MissionPoints)),
            ],
            masterDataProvider,
            now);
        var missions = TrackMissions([], masterDataProvider, now).ToList();
        if (completes)
        {
            missions.AddRange(NextSheetMissions(sheet, masterDataProvider, now).Where(next => missions.All(known => known.MasterMissionId != next.MasterMissionId)));
        }

        return new BingoReceipt(
            missions,
            [.. points, .. missionRewards.Points, .. sheetRewards.Points.Where(point => point.MasterId != MissionPointId)],
            missionRewards,
            sheetRewards,
            lines > drawn ? [new BingoSheetRecord(sheet.MasterBingoMissionSheetId, lines)] : []);
    }

    private void RecordMissions(params IEnumerable<MissionCount> counts)
    {
        _missionCounts.AddRange(counts);
        _missionsDue = true;
    }

    private IReadOnlyList<MissionProgress> TrackMissions(IReadOnlyList<MissionCount> counts, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (_missionLog.StartDay(now, Region, masterMissionId => masterDataProvider.FindMission(masterMissionId)?.IsDaily == true))
        {
            counts = [.. counts, new MissionCount(MissionTypes.LoginCount, 1)];
        }

        var available = AvailableMissions(masterDataProvider, now);
        foreach (var mission in available)
        {
            var matching = counts.Where(count => count.Counts(mission)).ToList();
            _missionLog.Count(mission, matching.Where(count => !count.KeepsBest).Sum(count => count.Amount));
            foreach (var best in matching.Where(count => count.KeepsBest))
            {
                _missionLog.KeepBest(mission, best.Amount);
            }
        }

        foreach (var mission in available.OrderBy(mission => mission.Type == MissionTypes.MissionClear))
        {
            if (MeasureOf(mission, masterDataProvider, now) is { } value)
            {
                _missionLog.Measure(mission, value);
            }
        }

        return [.. _missionLog.TakeTouched()
            .Select(masterDataProvider.FindMission)
            .OfType<MissionMasterInfo>()
            .Select(mission => _missionLog.StateOf(mission).ToProgress(mission.Goal))];
    }

    private List<MissionMasterInfo> AvailableMissions(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var bingoMissionIds = CurrentBingoSheets(masterDataProvider, now)
            .SelectMany(sheet => sheet.Cells)
            .Select(cell => cell.MasterMissionId)
            .ToHashSet();

        return [.. masterDataProvider.Missions
            .Where(mission => IsAvailable(mission, bingoMissionIds, masterDataProvider, now))
            .OrderBy(mission => mission.MasterMissionId)];
    }

    private bool IsAvailable(MissionMasterInfo mission, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        IsAvailable(
            mission,
            CurrentBingoSheets(masterDataProvider, now).SelectMany(sheet => sheet.Cells).Select(cell => cell.MasterMissionId).ToHashSet(),
            masterDataProvider,
            now);

    private bool IsAvailable(
        MissionMasterInfo mission, IReadOnlySet<long> bingoMissionIds, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        (!mission.IsBingoCell || bingoMissionIds.Contains(mission.MasterMissionId))
        && (!mission.IsChained || _missionLog.IsReceived(mission.UnlockingTriggerId))
        && (mission.Release.IsOpenAt(now, Region) || ChaptersInOpenSeason(mission, masterDataProvider, now).Any());

    private IEnumerable<QuestChapterMasterInfo> ChaptersInOpenSeason(
        MissionMasterInfo mission, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (!mission.IsBingoCell || mission.Type != MissionTypes.QuestChapterClear)
        {
            return [];
        }

        var target = masterDataProvider.GetQuestChapter(mission.ConditionA);

        return masterDataProvider.QuestChaptersOf(target.MasterQuestEpisodeId)
            .Where(chapter => chapter.IsAnotherSeasonOf(target) && chapter.Release.IsOpenAt(now, Region));
    }

    private IEnumerable<BingoSheetMasterInfo> CurrentBingoSheets(IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        masterDataProvider.BingoSheets
            .Where(sheet => sheet.Release.IsOpenAt(now, Region))
            .GroupBy(sheet => sheet.GroupId)
            .Select(group => group.OrderBy(sheet => sheet.Index)
                .FirstOrDefault(sheet => _missionLog.LinesOf(sheet.MasterBingoMissionSheetId) < BingoSheetMasterInfo.LineCount))
            .OfType<BingoSheetMasterInfo>();

    private IEnumerable<MissionProgress> NextSheetMissions(BingoSheetMasterInfo sheet, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        CurrentBingoSheets(masterDataProvider, now)
            .Where(next => next.GroupId == sheet.GroupId)
            .SelectMany(next => next.Cells)
            .Select(cell => masterDataProvider.FindMission(cell.MasterMissionId))
            .OfType<MissionMasterInfo>()
            .Select(mission => _missionLog.StateOf(mission).ToProgress(mission.Goal));

    private void OpenChainedMissions(IReadOnlyList<MissionMasterInfo> received, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var triggers = received.ToDictionary(mission => mission.MasterMissionId);
        foreach (var next in masterDataProvider.Missions.Where(mission => mission.IsChained && mission.Release.IsOpenAt(now, Region)))
        {
            if (triggers.TryGetValue(next.UnlockingTriggerId, out var trigger))
            {
                _missionLog.Open(next, trigger);
            }
        }
    }

    private (IReadOnlyList<Balance> Points, IReadOnlyList<QuestRewardMasterInfo> LevelRewards) AddMissionPoints(
        IReadOnlyList<MissionMasterInfo> received, IMasterDataProvider masterDataProvider)
    {
        var gained = received.Sum(mission => (long)mission.Point);
        if (gained <= 0)
        {
            return ([], []);
        }

        var before = Points.Of(MissionPointId).Quantity;
        var points = _wallet.ReceivePoints([new Balance(MissionPointId, (int)gained)]);
        var achievements = masterDataProvider.MissionAchievements;
        var levelRewards = MissionLevels
            .RewardGroupsBetween(MissionLevels.LevelOf(before, achievements), MissionLevels.LevelOf(before + gained, achievements), achievements)
            .SelectMany(masterDataProvider.QuestRewardsOf)
            .ToList();

        return (points, levelRewards);
    }

    private bool HasClearedChapterOf(MissionMasterInfo mission, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        QuestChapterAt(mission.ConditionA).ClearCount > 0
        || ChaptersInOpenSeason(mission, masterDataProvider, now).Any(chapter => QuestChapterAt(chapter.MasterQuestChapterId).ClearCount > 0);

    private long? MeasureOf(MissionMasterInfo mission, IMasterDataProvider masterDataProvider, DateTimeOffset now) => mission.Type switch
    {
        MissionTypes.LoginCount when mission.MasterMissionId is NewbieBingoLoginFourteenDaysId or NewbieBingoLoginThirtyDaysId =>
            Math.Max(_missionLog.StateOf(mission).Count, TotalLoginDaysFromNormalMissions(masterDataProvider)),
        MissionTypes.UserRank => Rank.Level,
        MissionTypes.QuestChapterClear or MissionTypes.QuestChapterClearSinglePlay =>
            HasClearedChapterOf(mission, masterDataProvider, now) ? 1 : 0,
        MissionTypes.QuestChapterClearTimeRank => BestTimeRankOf(mission.ConditionA, masterDataProvider) >= mission.ConditionB ? 1 : 0,
        MissionTypes.CharacterCollection => AllCharacters().Select(character => character.MasterCharacterId).Distinct().Count(),
        MissionTypes.MemoryGemCollection => _memoryGemCase.Gems.Select(gem => gem.MasterMemoryGemId).Distinct().Count(),
        MissionTypes.EquipmentCollection => _armory.Pieces.Select(piece => piece.MasterEquipmentId).Distinct().Count(),
        MissionTypes.EquipmentLevel => _armory.Pieces.Count(piece => piece.Level >= mission.ConditionA),
        MissionTypes.RefineCharacterRarity =>
            AllCharacters().Count(character => character.Rarity >= mission.ConditionA && character.Level >= mission.ConditionB),
        MissionTypes.MemoryGemLevel => _memoryGemCase.Gems.Count(gem => gem.Level >= mission.ConditionA),
        MissionTypes.MemoryGemRarityLevel => _memoryGemCase.Gems.Count(gem =>
            masterDataProvider.FindMemoryGem(gem.MasterMemoryGemId)?.Rarity == mission.ConditionA && gem.Level >= mission.ConditionB),
        MissionTypes.MissionClear => mission.TargetIdsA.Count(_missionLog.IsCleared),
        MissionTypes.AbyssFloor => HighestAbyssFloor(masterDataProvider),
        MissionTypes.WeaponLevelWeaponType =>
            WeaponLevels(masterDataProvider).FirstOrDefault(level => level.WeaponType == mission.ConditionA)?.Level ?? 0,
        MissionTypes.LinkLevel => LinkLevels(masterDataProvider).Count(level => level.Level >= mission.ConditionA),
        MissionTypes.FriendCount => _friendCount,
        MissionTypes.RankingHighScore => _rankingLog.RecordOf(mission.ConditionA).Best?.Score.TotalScore >= mission.ConditionB ? 1 : 0,
        MissionTypes.EquipmentSeries => GearSetsOfCharacters(masterDataProvider).Count(sets => sets.HasArmorSet),
        MissionTypes.EquipmentAccessorySeries => GearSetsOfCharacters(masterDataProvider).Count(sets => sets.HasAccessorySet),
        MissionTypes.EquipmentSeriesEfficacy => GearSetsOfCharacters(masterDataProvider).Count(sets => sets.Has(mission.ConditionA)),
        _ => null,
    };

    private long TotalLoginDaysFromNormalMissions(IMasterDataProvider masterDataProvider) =>
        masterDataProvider.Missions
            .Where(mission => mission.Category == MissionMasterInfo.NormalCategory && mission.Type == MissionTypes.LoginCount)
            .Select(mission => _missionLog.StateOf(mission).Count)
            .DefaultIfEmpty()
            .Max();

    private IEnumerable<GearSets> GearSetsOfCharacters(IMasterDataProvider masterDataProvider) =>
        _armory.Pieces
            .Where(piece => piece.CharacterId.Length > 0)
            .GroupBy(piece => piece.CharacterId)
            .Select(worn => GearSets.Of(worn, masterDataProvider));

    private int HighestAbyssFloor(IMasterDataProvider masterDataProvider) =>
        _questLog.Chapters
            .Where(record => record.ClearCount > 0)
            .Select(record => masterDataProvider.GetQuestChapter(record.MasterQuestChapterId))
            .Where(chapter => masterDataProvider.AbyssOfEpisode(chapter.MasterQuestEpisodeId) is not null)
            .Select(chapter => chapter.ChapterNum)
            .DefaultIfEmpty(0)
            .Max();

    private int BestTimeRankOf(long masterQuestChapterId, IMasterDataProvider masterDataProvider)
    {
        var record = QuestChapterAt(masterQuestChapterId);
        if (record.ClearCount == 0)
        {
            return 0;
        }

        var masterInfo = masterDataProvider.GetQuestChapter(masterQuestChapterId);

        return masterDataProvider.FindQuestTimeRank(masterInfo.MasterQuestTimeRankId)?.RankOf(record.ClearTime) ?? 0;
    }

    private GrantedRewards GrantMissionRewards(
        IReadOnlyList<(QuestRewardMasterInfo Reward, long ReasonId)> rewards, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        GrantOrSend(rewards, masterDataProvider, now);

    private void AddTitle(long masterTitleId) =>
        Profile = Profile.TitleIds.Contains(masterTitleId) ? Profile : Profile with { TitleIds = [.. Profile.TitleIds, masterTitleId] };

    private EquipmentRecord? GrantFixedEquipment(long masterFixedEquipmentId, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (masterDataProvider.FindFixedEquipment(masterFixedEquipmentId) is not { } piece)
        {
            return null;
        }

        var known = masterDataProvider.EquipmentSubOptionsOf(piece.Rarity);
        var exp = masterDataProvider.EquipmentLevels.FirstOrDefault(row => row.Level == piece.Level)?.RequiredExp ?? 0;

        return _armory.AddGrown(
            piece.MasterEquipmentId,
            piece.Rarity,
            piece.Level,
            exp,
            piece.MasterEquipmentMainOptionId,
            [.. piece.SubOptions.Select(subOption => new EquipmentSubOption(
                subOption.MasterEquipmentSubOptionId,
                subOption.Value,
                subOption.ValueUpCount,
                true,
                known.FirstOrDefault(row => row.MasterEquipmentSubOptionId == subOption.MasterEquipmentSubOptionId)?.MaxValue == subOption.Value))],
            now);
    }
}
