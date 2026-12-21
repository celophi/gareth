using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Domain.Staminas;

public sealed record StaminaRecoveryOutcome(UserStatus Status, int Gems, IReadOnlyList<Balance> Items);
