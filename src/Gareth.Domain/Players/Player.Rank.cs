using Gareth.Domain.Characters;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    private void GainRankExp(int exp, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var levels = new CharacterLevels(masterDataProvider.UserLevelExp);
        if (exp <= 0 || levels.IsEmpty)
        {
            return;
        }

        var total = (int)Math.Min(Rank.Exp + exp, levels.TotalExpOf(levels.MaxLevel));
        var before = Rank.Level;
        Rank = new UserRank(total, levels.LevelOf(total));
        if (Rank.Level > before)
        {
            RefillStamina(masterDataProvider, now);
        }
    }
}
