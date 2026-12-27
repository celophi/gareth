using System.Text.Json;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, QuestChapterMasterInfo> questChapters = Load("MasterQuestChapter.json", ReadQuestChapters, options.Directory);
    private readonly Dictionary<long, List<QuestRewardMasterInfo>> questRewards = Load("MasterReward.json", ReadQuestRewards, options.Directory);
    private readonly Dictionary<long, long> tutorialRewardGroups = Load("MasterTutorial.json", ReadTutorialRewardGroups, options.Directory);
    private readonly Dictionary<long, List<TreasureChestMasterInfo>> treasureChests = Load("MasterTreasureChest.json", ReadTreasureChests, options.Directory);
    private readonly Dictionary<long, QuestDropMasterInfo> questDrops = Load("MasterQuestDrop.json", ReadQuestDrops, options.Directory);
    private readonly Dictionary<int, List<QuestMissionMasterInfo>> questMissions = Load("MasterQuestMission.json", ReadQuestMissions, options.Directory);
    private readonly Dictionary<long, QuestTimeRankMasterInfo> questTimeRanks = Load("MasterQuestTimeRank.json", ReadQuestTimeRanks, options.Directory);
    private readonly Dictionary<long, QuestEpisodeRow> episodes = Load("MasterQuestEpisode.json", ReadEpisodes, options.Directory);
    private readonly Dictionary<long, List<QuestBonusMasterInfo>> questBonuses = Load("MasterQuestBonus.json", ReadQuestBonuses, options.Directory);
    private readonly Dictionary<long, QuestCampaignRow> questCampaigns = Load("MasterQuestCampaign.json", ReadQuestCampaigns, options.Directory);

    public IReadOnlyList<EventPointMasterInfo> EventPoints =>
        [.. episodes.Values
            .SelectMany(episode => new[]
            {
                (MasterPointId: episode.EventPointId, IsHard: false, Episode: episode),
                (MasterPointId: episode.HardEventPointId, IsHard: true, Episode: episode),
            })
            .Where(point => point.MasterPointId > 0)
            .GroupBy(point => point.MasterPointId)
            .OrderBy(group => group.Key)
            .Select(group => group.OrderBy(point => point.Episode.MasterQuestEpisodeId).First())
            .Select(point => new EventPointMasterInfo(
                point.MasterPointId,
                point.Episode.ReleaseLabel ?? string.Empty,
                point.IsHard,
                ReleaseOf(point.Episode.ReleaseLabel)))];

    public QuestChapterMasterInfo GetQuestChapter(long masterQuestChapterId) =>
        questChapters.TryGetValue(masterQuestChapterId, out var chapter)
            ? chapter with
            {
                StaminaType = episodeStaminaTypes.GetValueOrDefault(chapter.MasterQuestEpisodeId, QuestChapterMasterInfo.NormalStaminaType),
                MasterMemoryGemId = episodeMemoryGemChapters.GetValueOrDefault(masterQuestChapterId),
                EpisodeType = episodes.GetValueOrDefault(chapter.MasterQuestEpisodeId)?.EpisodeType ?? 0,
                EventPointId = episodes.GetValueOrDefault(chapter.MasterQuestEpisodeId)?.EventPointId ?? 0,
                HardEventPointId = episodes.GetValueOrDefault(chapter.MasterQuestEpisodeId)?.HardEventPointId ?? 0,
            }
            : new QuestChapterMasterInfo(masterQuestChapterId, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    public IReadOnlyList<QuestCampaignMasterInfo> QuestCampaignsOf(long masterQuestChapterId, long masterQuestEpisodeId) =>
        [
            .. questCampaigns.Values
                .Where(row => (row.MasterQuestChapterId != 0 && row.MasterQuestChapterId == masterQuestChapterId)
                    || (row.MasterQuestChapterId == 0 && row.MasterQuestEpisodeId == masterQuestEpisodeId))
                .Select(row => new QuestCampaignMasterInfo(
                    row.MasterQuestEpisodeId,
                    row.MasterQuestChapterId,
                    row.ConsumeStaminaRatio,
                    ReleaseOf(row.ReleaseLabel),
                    row.DropTrialsRatio)),
        ];

    public IReadOnlyList<QuestRewardMasterInfo> QuestRewardsOf(long masterRewardGroupId) =>
        questRewards.TryGetValue(masterRewardGroupId, out var rows) ? rows : [];

    public IReadOnlyList<QuestRewardMasterInfo> TutorialRewardsOf(long masterTutorialId) =>
        tutorialRewardGroups.TryGetValue(masterTutorialId, out var rewardGroup) ? QuestRewardsOf(rewardGroup) : [];

    public IReadOnlyList<TreasureChestMasterInfo> TreasureChestsOf(long masterQuestChapterId) =>
        treasureChests.TryGetValue(masterQuestChapterId, out var rows) ? rows : [];

    public IReadOnlyList<QuestMissionMasterInfo> QuestMissionsOf(int masterQuestMissionGroupId) =>
        questMissions.TryGetValue(masterQuestMissionGroupId, out var rows) ? rows : [];

    public QuestTimeRankMasterInfo? FindQuestTimeRank(long masterQuestTimeRankId) =>
        questTimeRanks.GetValueOrDefault(masterQuestTimeRankId);

    public IReadOnlyList<QuestBonusMasterInfo> QuestBonusesOf(long masterQuestEpisodeId) =>
        questBonuses.TryGetValue(masterQuestEpisodeId, out var rows) ? rows : [];

    public IReadOnlyList<QuestDropMasterInfo> QuestDropsOf(long masterQuestDropGroupId) =>
        QuestDropGroups.TryGetValue(masterQuestDropGroupId, out var rows) ? rows : [];

    public QuestDropMasterInfo? FindQuestDrop(long masterQuestDropId) =>
        questDrops.TryGetValue(masterQuestDropId, out var drop) ? drop : null;

    public QuestRewardMasterInfo? FindReward(long masterRewardId) =>
        RewardsById.TryGetValue(masterRewardId, out var reward) ? reward : null;

    private Dictionary<long, QuestRewardMasterInfo> RewardsById =>
        rewardsById ??= questRewards.Values.SelectMany(rows => rows).ToDictionary(row => row.MasterRewardId);

    private Dictionary<long, QuestRewardMasterInfo>? rewardsById;

    private Dictionary<long, List<QuestDropMasterInfo>> QuestDropGroups =>
        questDropGroups ??= questDrops.Values
            .GroupBy(drop => drop.MasterQuestDropGroupId)
            .ToDictionary(group => group.Key, group => group.ToList());

    private Dictionary<long, List<QuestDropMasterInfo>>? questDropGroups;

    private const int NormalDifficulty = 1;

    private static Dictionary<long, QuestChapterMasterInfo> ReadQuestChapters(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestChapterRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestChapterId, row => new QuestChapterMasterInfo(
                row.MasterQuestChapterId,
                row.MasterQuestEpisodeId,
                row.ConsumeStamina,
                row.RewardUserExp,
                row.RewardUnitExp,
                row.RewardGold,
                row.FirstClearMasterRewardGroupId,
                row.ClearMasterRewardGroupId,
                row.MasterQuestMissionGroupId,
                row.MasterQuestTimeRankId)
            {
                CanContinue = row.CanContinue != 0,
                MaxContinueCount = row.MaxContinueCount,
                ContinueGemAmount = row.ContinueGemAmount,
                ChapterNum = row.ChapterNum,
                ChapterUnlockValue = row.ChapterUnlockValue,
                CanMultiplay = row.CanMultiplay != 0,
                MultiPlayerCount = row.MultiPlayerCount,
            });

    private static Dictionary<long, QuestEpisodeRow> ReadEpisodes(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestEpisodeRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestEpisodeId);

    private static Dictionary<long, List<QuestBonusMasterInfo>> ReadQuestBonuses(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestBonusRow>>(stream, SerializationOptions)!
            .Where(row => row.TargetType == QuestBonusRow.CharacterTarget && row.BonusType == QuestBonusRow.NormalBonus)
            .GroupBy(row => row.MasterQuestEpisodeId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new QuestBonusMasterInfo(row.BonusTargetId, row.LimitBreakCount, row.Ratio)).ToList());

    private static Dictionary<long, QuestCampaignRow> ReadQuestCampaigns(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestCampaignRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterQuestCampaignId);

    private static Dictionary<long, List<QuestRewardMasterInfo>> ReadQuestRewards(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestRewardRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterRewardGroupId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new QuestRewardMasterInfo(
                    row.MasterRewardId,
                    row.MasterRewardGroupId,
                    (RewardType)row.RewardType,
                    row.RewardItemId,
                    row.Quantity,
                    row.ReceiveType == QuestRewardRow.GiftReceiveType)).ToList());

    private static Dictionary<long, long> ReadTutorialRewardGroups(Stream stream) =>
        JsonSerializer.Deserialize<List<TutorialRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterTutorialId, row => row.MasterRewardGroupId);

    private static Dictionary<long, List<TreasureChestMasterInfo>> ReadTreasureChests(Stream stream) =>
        JsonSerializer.Deserialize<List<TreasureChestRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterQuestChapterId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new TreasureChestMasterInfo(row.MasterTreasureChestId, row.MasterRewardGroupId)).ToList());

    private static Dictionary<long, QuestDropMasterInfo> ReadQuestDrops(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestDropMasterInfo>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestDropId);

    private static Dictionary<int, List<QuestMissionMasterInfo>> ReadQuestMissions(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestMissionRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterQuestMissionGroupId)
            .ToDictionary(group => group.Key, group =>
                group.OrderBy(row => row.Order)
                    .Select(row => new QuestMissionMasterInfo(
                        row.MasterQuestMissionId, row.MissionType, row.RequiredValue, row.MasterRewardGroupId))
                    .ToList());

    private static Dictionary<long, QuestTimeRankMasterInfo> ReadQuestTimeRanks(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestTimeRankMasterInfo>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestTimeRankId);

    private sealed record QuestChapterRow
    {
        public long MasterQuestChapterId { get; init; }

        public int ChapterNum { get; init; }

        public long ChapterUnlockValue { get; init; }

        public long MasterQuestEpisodeId { get; init; }

        public int Difficulty { get; init; }

        public int MemoryGemUnlockArea { get; init; }

        public int ConsumeStamina { get; init; }

        public int RewardUserExp { get; init; }

        public int RewardUnitExp { get; init; }

        public int RewardGold { get; init; }

        public long FirstClearMasterRewardGroupId { get; init; }

        public long ClearMasterRewardGroupId { get; init; }

        public int MasterQuestMissionGroupId { get; init; }

        public long MasterQuestTimeRankId { get; init; }

        public int CanContinue { get; init; }

        public int CanMultiplay { get; init; }

        public int MultiPlayerCount { get; init; }

        public int MaxContinueCount { get; init; }

        public int ContinueGemAmount { get; init; }
    }

    private sealed record QuestMissionRow
    {
        public long MasterQuestMissionId { get; init; }

        public int MasterQuestMissionGroupId { get; init; }

        public int MissionType { get; init; }

        public int RequiredValue { get; init; }

        public int Order { get; init; }

        public long MasterRewardGroupId { get; init; }
    }

    private sealed record QuestRewardRow
    {
        public const int GiftReceiveType = 1;

        public long MasterRewardId { get; init; }

        public long MasterRewardGroupId { get; init; }

        public int RewardType { get; init; }

        public long RewardItemId { get; init; }

        public int Quantity { get; init; }

        public int ReceiveType { get; init; }
    }

    private sealed record QuestEpisodeRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterQuestEpisodeId { get; init; }

        public long MasterMemoryGemId { get; init; }

        public int StaminaType { get; init; } = QuestChapterMasterInfo.NormalStaminaType;

        public int EpisodeType { get; init; }

        public long EventPointId { get; init; }

        public long HardEventPointId { get; init; }
    }

    private sealed record QuestBonusRow
    {
        public const int CharacterTarget = 1;
        public const int NormalBonus = 1;

        public long MasterQuestEpisodeId { get; init; }

        public int TargetType { get; init; }

        public long BonusTargetId { get; init; }

        public int BonusType { get; init; }

        public int Ratio { get; init; }

        public int LimitBreakCount { get; init; }
    }

    private sealed record QuestCampaignRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterQuestCampaignId { get; init; }

        public long MasterQuestEpisodeId { get; init; }

        public long MasterQuestChapterId { get; init; }

        public int ConsumeStaminaRatio { get; init; } = QuestCampaignMasterInfo.FullRatio;

        public int DropTrialsRatio { get; init; } = QuestCampaignMasterInfo.FullRatio;
    }

    private sealed record TutorialRow
    {
        public long MasterTutorialId { get; init; }

        public long MasterRewardGroupId { get; init; }
    }

    private sealed record TreasureChestRow
    {
        public long MasterTreasureChestId { get; init; }

        public long MasterQuestChapterId { get; init; }

        public long MasterRewardGroupId { get; init; }
    }
}
