using Gareth.Domain.Identity;
using Gareth.Domain.Players;

namespace Gareth.Application.Operations;

public sealed record AccountOverview(DeviceAccount Account, PlayerName? Player);
