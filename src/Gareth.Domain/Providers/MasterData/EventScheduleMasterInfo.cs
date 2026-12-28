namespace Gareth.Domain.Providers.MasterData;

public sealed record EventScheduleMasterInfo(long MasterQuestEpisodeId, string ReleaseLabel, DateTimeOffset OpenAt, DateTimeOffset? CloseAt)
{
    public bool IsOpenAt(DateTimeOffset shownNow) => OpenAt <= shownNow && (CloseAt is not { } close || shownNow <= close);
}
