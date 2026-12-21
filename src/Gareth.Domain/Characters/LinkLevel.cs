namespace Gareth.Domain.Characters;

public sealed record LinkLevel(long MasterIdentityId, int Exp, int Level, int ReceivedLevel, bool IsConfirmed)
{
    public static LinkLevel Fresh(long masterIdentityId) => new(masterIdentityId, 0, 1, 0, false);

    public bool HasRewardToReceive => ReceivedLevel < Level;
}
