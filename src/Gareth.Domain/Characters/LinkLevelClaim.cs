namespace Gareth.Domain.Characters;

public sealed record LinkLevelClaim(IReadOnlyList<LinkLevel> LinkLevels, IReadOnlyList<long> MasterRewardGroupIds);
