using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Staminas;

namespace Gareth.Api.Staminas;

public sealed record StaminaRecoveryResponseViewModel(
    int Code,
    UserStatusStructViewModel UpdatedUserStatus,
    GemStructViewModel UpdatedGem,
    IReadOnlyList<ItemStructViewModel> UpdatedItems)
{
    public static StaminaRecoveryResponseViewModel From(StaminaRecoveryOutcome outcome) => new(
        0,
        UserStatusStructViewModel.From(outcome.Status),
        new GemStructViewModel(0, outcome.Gems),
        [.. outcome.Items.Select(ItemStructViewModel.From)]);
}
