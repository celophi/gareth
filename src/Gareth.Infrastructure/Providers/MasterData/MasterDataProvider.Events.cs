using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private const int EventEpisodeType = 4;

    private readonly Dictionary<long, EventRow> events = Load(
        "MasterEvent.json",
        stream => JsonSerializer.Deserialize<List<EventRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterEventId),
        options.Directory);
    private readonly Dictionary<long, List<RankingRewardMasterInfo>> rankingRewards = Load(
        "MasterEventRankingReward.json",
        stream => JsonSerializer.Deserialize<List<RankingRewardRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterEventId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(row => new RankingRewardMasterInfo(row.MasterEventRankingRewardId, row.MaxRank, row.MinRank, row.MasterRewardGroupId))
                    .OrderBy(reward => reward.HighestRank)
                    .ToList()),
        options.Directory);
    private readonly Dictionary<long, RankingScoreMasterInfo> rankingScores = Load(
        "MasterEventRankingScore.json",
        stream => JsonSerializer.Deserialize<List<RankingScoreMasterInfo>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestChapterId),
        options.Directory);
    private readonly Dictionary<long, EpisodePlayLimitMasterInfo> playLimits = Load(
        "MasterQuestEpisode.json",
        stream => JsonSerializer.Deserialize<List<PlayLimitRow>>(stream, SerializationOptions)!
            .Where(row => row.DefaultPlayCount > 0)
            .ToDictionary(
                row => row.MasterQuestEpisodeId,
                row => new EpisodePlayLimitMasterInfo(row.MasterQuestEpisodeId, row.DefaultPlayCount, (PlayCountReset)row.PlayCountResetType)),
        options.Directory);

    private readonly Dictionary<long, string> eventEpisodeReleases = Load(
        "MasterQuestEpisode.json",
        stream => JsonSerializer.Deserialize<List<EpisodeReleaseRow>>(stream, SerializationOptions)!
            .Where(row => row.EpisodeType == EventEpisodeType && row.ReleaseLabel is not null)
            .ToDictionary(row => row.MasterQuestEpisodeId, row => row.ReleaseLabel!),
        options.Directory);

    public IReadOnlyList<EventMasterInfo> Events() => [.. events.Values.Select(EventOf)];

    public EventMasterInfo? FindEvent(long masterEventId) => events.TryGetValue(masterEventId, out var row) ? EventOf(row) : null;

    public EventMasterInfo? EventOfEpisode(long masterQuestEpisodeId) =>
        events.Values.FirstOrDefault(row => row.MasterQuestEpisodeId == masterQuestEpisodeId) is { } row ? EventOf(row) : null;

    public IReadOnlyList<RankingRewardMasterInfo> RankingRewardsOf(long masterEventId) =>
        rankingRewards.TryGetValue(masterEventId, out var rewards) ? rewards : [];

    public RankingScoreMasterInfo? FindRankingScore(long masterQuestChapterId) => rankingScores.GetValueOrDefault(masterQuestChapterId);

    public EpisodePlayLimitMasterInfo? FindPlayLimit(long masterQuestEpisodeId) => playLimits.GetValueOrDefault(masterQuestEpisodeId);

    public IReadOnlyList<EventScheduleMasterInfo> EventSchedule() =>
        [.. eventEpisodeReleases
            .GroupBy(episode => episode.Value)
            .Select(label => (EpisodeId: label.Min(episode => episode.Key), Label: label.Key, Release: ReleaseOf(label.Key)))
            .Where(episode => episode.Release.OpenAt is { } open && open != DateTime.MaxValue)
            .Select(episode => new EventScheduleMasterInfo(
                episode.EpisodeId,
                episode.Label,
                ShownAt(episode.Release.OpenAt!.Value),
                episode.Release.CloseAt is { } close ? ShownAt(close) : null))
            .OrderBy(episode => episode.OpenAt)
            .ThenBy(episode => episode.MasterQuestEpisodeId)];

    private DateTimeOffset ShownAt(DateTime actual) => calendar.ShownAt(new DateTimeOffset(actual, TimeSpan.Zero));

    private EventMasterInfo EventOf(EventRow row) => new(
        row.MasterEventId,
        row.MasterQuestEpisodeId,
        row.EventType,
        row.IsFullParty,
        ReleaseOf(row.ReleaseLabel),
        ReleaseOf(row.ResultReleaseLabel));

    private sealed record EventRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterEventId { get; init; }

        public long MasterQuestEpisodeId { get; init; }

        public int EventType { get; init; }

        public bool IsFullParty { get; init; }

        public string? ResultReleaseLabel { get; init; }
    }

    private sealed record RankingRewardRow
    {
        public long MasterEventRankingRewardId { get; init; }

        public long MasterEventId { get; init; }

        public int MaxRank { get; init; }

        public int MinRank { get; init; }

        public long MasterRewardGroupId { get; init; }
    }

    private sealed record EpisodeReleaseRow
    {
        public long MasterQuestEpisodeId { get; init; }

        public int EpisodeType { get; init; }

        public string? ReleaseLabel { get; init; }
    }

    private sealed record PlayLimitRow
    {
        public long MasterQuestEpisodeId { get; init; }

        public int DefaultPlayCount { get; init; }

        public int PlayCountResetType { get; init; }
    }
}
