using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Domain.Missions;

public sealed record MissionReceipt(IReadOnlyList<MissionProgress> Missions, IReadOnlyList<Balance> Points, GrantedRewards Granted);
