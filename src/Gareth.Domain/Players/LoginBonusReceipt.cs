namespace Gareth.Domain.Players;

public sealed record LoginBonusReceipt(IReadOnlyList<LoginBonusRecord> UpdatedLoginBonuses, GrantedRewards Rewards)
{
    public bool IsReceived => UpdatedLoginBonuses.Count > 0;
}
