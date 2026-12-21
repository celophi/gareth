using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Staminas;

namespace Gareth.Api.Staminas;

public sealed record StaminaRecoveryResponseViewModel(
    int Code,
    UserStatusViewModel UpdatedUserStatus,
    GemStructViewModel UpdatedGem,
    IReadOnlyList<ItemStructViewModel> UpdatedItems)
{
    public static StaminaRecoveryResponseViewModel From(StaminaRecoveryOutcome outcome) => new(
        0,
        UserStatusViewModel.From(outcome.Status),
        new GemStructViewModel(0, outcome.Gems),
        [.. outcome.Items.Select(ItemStructViewModel.From)]);
}
