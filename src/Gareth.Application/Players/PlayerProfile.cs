using Gareth.Domain.Characters;
using Gareth.Domain.Players;

namespace Gareth.Application.Players;

public sealed record PlayerProfile(UserStatus Status, IReadOnlyList<WeaponLevel> WeaponLevels);
