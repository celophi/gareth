using Gareth.Domain.Players;

namespace Gareth.Domain.Characters;

public sealed record LinkLevelReceipt(IReadOnlyList<LinkLevel> LinkLevels, GrantedRewards Granted);
