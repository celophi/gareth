using Gareth.Domain.Characters;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class LevelBookMapping
{
    public static PlayerDataModel WithLevelBooks(this PlayerDataModel data, Player player) => data with
    {
        LinkLevels = [.. player.StoredLinkLevels.Select(level => new LinkLevelDataModel
        {
            MasterIdentityId = level.MasterIdentityId,
            Exp = level.Exp,
            Level = level.Level,
            ReceivedLevel = level.ReceivedLevel,
            IsConfirmed = level.IsConfirmed,
        })],
        WeaponLevels = [.. player.StoredWeaponLevels.Select(level => new WeaponLevelDataModel
        {
            WeaponType = level.WeaponType,
            Exp = level.Exp,
            Level = level.Level,
        })],
    };

    public static LinkLevelBook LinkLevelBookOf(PlayerDataModel data) => new(data.LinkLevels.Select(level =>
        new LinkLevel(level.MasterIdentityId, level.Exp, level.Level, level.ReceivedLevel, level.IsConfirmed)));

    public static WeaponLevelBook WeaponLevelBookOf(PlayerDataModel data) => new(data.WeaponLevels.Select(level =>
        new WeaponLevel(level.WeaponType, level.Exp, level.Level)));
}
