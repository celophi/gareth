using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.LoginBonuses;

public record LoginBonusReceiveResponseViewModel(
    int Code,
    IReadOnlyList<object> UpdatedLoginBonuses,
    RewardStructViewModel Reward);
