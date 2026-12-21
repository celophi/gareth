using Gareth.Domain.MemoryGems;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class MemoryGemCaseMapping
{
    public static PlayerDataModel WithMemoryGemCase(this PlayerDataModel data, Player player) => data with
    {
        MemoryGems = [.. player.MemoryGems.Select(gem => new MemoryGemDataModel
        {
            MemoryGemId = gem.MemoryGemId,
            MasterMemoryGemId = gem.MasterMemoryGemId,
            Exp = gem.Exp,
            Level = gem.Level,
            LimitBreakCount = gem.LimitBreakCount,
            CharacterId = gem.CharacterId,
            IsLocked = gem.IsLocked,
            RegisteredAt = gem.RegisteredAt.ToUnixTimeSeconds(),
        })],
        MemoryGemSequence = player.MemoryGemSeq,
    };

    public static MemoryGemCase MemoryGemCaseOf(PlayerDataModel data) => new(
        data.MemoryGems.Select(gem => new MemoryGemRecord(
            gem.MemoryGemId,
            gem.MasterMemoryGemId,
            gem.Exp,
            gem.Level,
            gem.LimitBreakCount,
            gem.CharacterId,
            gem.IsLocked,
            UnixTime.From(gem.RegisteredAt))),
        data.MemoryGemSequence);
}
