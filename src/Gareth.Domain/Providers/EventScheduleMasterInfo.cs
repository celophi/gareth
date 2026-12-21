namespace Gareth.Domain.Providers;

public sealed record EventScheduleMasterInfo(long MasterQuestEpisodeId, string ReleaseLabel, DateTimeOffset OpenAt, DateTimeOffset? CloseAt);
