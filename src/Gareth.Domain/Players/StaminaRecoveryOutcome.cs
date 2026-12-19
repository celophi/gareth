using Gareth.Domain.Inventories;

namespace Gareth.Domain.Players;

public sealed record StaminaRecoveryOutcome(UserStatus Status, int Gems, IReadOnlyList<Balance> Items);
