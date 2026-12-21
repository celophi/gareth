namespace Gareth.Shared;

public sealed record ScheduledEventSummary(
    long MasterQuestEpisodeId,
    string Name,
    string ReleaseLabel,
    DateTimeOffset OpenAt,
    DateTimeOffset? CloseAt,
    bool IsOpen,
    bool CanOpen);
