using Gareth.Domain.Characters;
using Gareth.Domain.ManaBoards;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class RosterMapping
{
    public static PlayerDataModel WithRoster(this PlayerDataModel data, Player player) => data with
    {
        Characters = [.. player.Characters.Select(character => new CharacterDataModel
        {
            CharacterId = character.CharacterId,
            MasterCharacterId = character.MasterCharacterId,
            Rarity = character.Rarity,
            Level = character.Level,
            Exp = character.Exp,
            MasterWeaponId = character.MasterWeaponId,
            RegisteredAt = character.RegisteredAt.ToUnixTimeSeconds(),
            StatusItems = BalanceMapping.ToData(character.StatusItems),
            StrategyIds = [.. character.StrategyIds],
            IsLocked = character.IsLocked,
            LimitBreakCount = character.LimitBreakCount,
        })],
        CharacterSequence = player.CharacterSeq,
        CompanionMasterCharacterId = player.CompanionMasterCharacterId,
        StarterCharacters = [.. player.StarterProgress.Select(progress => new CharacterDataModel
        {
            CharacterId = progress.CharacterId,
            Level = progress.Level,
            Exp = progress.Exp,
            StatusItems = BalanceMapping.ToData(progress.StatusItems),
            MasterWeaponId = progress.MasterWeaponId,
            StrategyIds = [.. progress.StrategyIds],
            IsLocked = progress.IsLocked,
            Rarity = progress.Rarity,
            LimitBreakCount = progress.LimitBreakCount,
        })],
        Weapons = [.. player.KeptWeapons.Select(weapon => new WeaponDataModel
        {
            MasterWeaponId = weapon.MasterWeaponId,
            RegisteredAt = weapon.RegisteredAt.ToUnixTimeSeconds(),
        })],
        ManaBoards = [.. player.ManaBoards.Select(board => new ManaBoardDataModel
        {
            CharacterId = board.CharacterId,
            UnlockedPanelIds = [.. board.UnlockedPanelIds],
        })],
    };

    public static Roster RosterOf(PlayerDataModel data) => new(
        data.Characters.Select(character => new CharacterRecord(
            character.CharacterId,
            character.MasterCharacterId,
            character.Rarity,
            character.Level,
            character.Exp,
            character.MasterWeaponId,
            UnixTime.From(character.RegisteredAt))
        {
            StatusItems = [.. character.StatusItems.Select(BalanceMapping.BalanceOf)],
            StrategyIds = character.StrategyIds,
            IsLocked = character.IsLocked,
            LimitBreakCount = character.LimitBreakCount,
        }),
        data.StarterCharacters.Select(starter => new CharacterProgress(
            starter.CharacterId, starter.Level, starter.Exp, [.. starter.StatusItems.Select(BalanceMapping.BalanceOf)])
        {
            MasterWeaponId = starter.MasterWeaponId,
            StrategyIds = starter.StrategyIds,
            IsLocked = starter.IsLocked,
            Rarity = starter.Rarity,
            LimitBreakCount = starter.LimitBreakCount,
        }),
        data.CharacterSequence,
        data.Weapons.Select(weapon => new PlayerWeapon(weapon.MasterWeaponId, UnixTime.From(weapon.RegisteredAt))),
        data.ManaBoards.Select(board => new ManaBoard(board.CharacterId, board.UnlockedPanelIds)),
        data.CompanionMasterCharacterId);
}
