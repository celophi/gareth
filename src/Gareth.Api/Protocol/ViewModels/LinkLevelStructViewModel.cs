using Gareth.Domain.Characters;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record LinkLevelStructViewModel(long MasterIdentityId, int Exp, int Level, int ReceivedLevel, bool IsConfirmed)
{
    public static LinkLevelStructViewModel From(LinkLevel level) =>
        new(level.MasterIdentityId, level.Exp, level.Level, level.ReceivedLevel, level.IsConfirmed);
}
