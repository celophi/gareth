using Gareth.Domain.Players;

namespace Gareth.Domain.LoginBonuses;

public sealed record LoginBonusReceipt(IReadOnlyList<LoginBonusRecord> UpdatedLoginBonuses, GrantedRewards Rewards)
{
    public bool IsReceived => UpdatedLoginBonuses.Count > 0;
}
