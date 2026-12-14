using Gareth.Domain.Identity;
using Gareth.Domain.Players;

namespace Gareth.Domain.Operations;

public sealed record AccountOverview(DeviceAccount Account, Player? Player);
