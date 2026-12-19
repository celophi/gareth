using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.LoginBonuses;

public sealed record LoginBonusReceiveResponseViewModel(
    int Code,
    IReadOnlyList<LoginBonusStructViewModel> UpdatedLoginBonuses,
    RewardStructViewModel Reward);
