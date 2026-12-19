using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<PlayerWeapon> KeptWeapons => _weapons;

    public IReadOnlyList<PlayerWeapon> Weapons =>
        [
            .. AllCharacters()
                .Where(character => character.MasterWeaponId != 0)
                .Select(character => new PlayerWeapon(character.MasterWeaponId, character.RegisteredAt))
                .Concat(_weapons)
                .GroupBy(weapon => weapon.MasterWeaponId)
                .Select(weapons => weapons.MinBy(weapon => weapon.RegisteredAt)!),
        ];

    public IReadOnlyList<WeaponLevel> WeaponLevels(IMasterDataProvider masterDataProvider) =>
        [.. Weapons.Select(weapon => masterDataProvider.WeaponTypeOf(weapon.MasterWeaponId)).Distinct().Select(weaponType => new WeaponLevel(weaponType, 0, 1))];

    public CharacterSet SetCharacters(IReadOnlyList<CharacterChange> changes, IMasterDataProvider masterDataProvider)
    {
        List<string> changedIds = [];
        foreach (var change in changes)
        {
            var character = CharacterOf(change.CharacterId);
            var masterWeaponId = change.MasterWeaponId ?? character.MasterWeaponId;
            if (masterWeaponId != character.MasterWeaponId)
            {
                EnsureWearable(character, masterWeaponId, masterDataProvider);
                KeepWeapons([character.MasterWeaponId], character.RegisteredAt);
            }

            SaveCharacter(character with
            {
                MasterWeaponId = masterWeaponId,
                StrategyIds = [.. change.StrategyIds ?? character.StrategyIds],
                IsLocked = change.IsLocked ?? character.IsLocked,
            });
            changedIds.Add(character.CharacterId);
        }

        foreach (var characterId in changedIds.ToList())
        {
            var wearer = CharacterOf(characterId);
            if (wearer.MasterWeaponId == DefaultWeaponOf(wearer, masterDataProvider))
            {
                continue;
            }

            foreach (var other in AllCharacters().Where(other => other.CharacterId != characterId && other.MasterWeaponId == wearer.MasterWeaponId))
            {
                SaveCharacter(other with { MasterWeaponId = DefaultWeaponOf(other, masterDataProvider) });
                changedIds.Add(other.CharacterId);
            }
        }

        return new CharacterSet(this, [.. changedIds.Distinct().Select(CharacterOf)]);
    }

    private void EnsureWearable(CharacterRecord character, long masterWeaponId, IMasterDataProvider masterDataProvider)
    {
        var master = masterDataProvider.GetCharacter(character.MasterCharacterId);
        if (masterWeaponId == master.MasterWeaponId)
        {
            return;
        }

        var weapon = masterDataProvider.FindWeapon(masterWeaponId);
        var defaultWeapon = masterDataProvider.FindWeapon(master.MasterWeaponId);
        var isOwned = Weapons.Any(owned => owned.MasterWeaponId == masterWeaponId);

        if (weapon is null
            || defaultWeapon is null
            || !isOwned
            || !weapon.IsCustom
            || weapon.WeaponType != defaultWeapon.WeaponType
            || (weapon.MasterIdentityId != 0 && weapon.MasterIdentityId != master.MasterIdentityId))
        {
            throw new GameException(
                GameErrorType.CharacterWeaponInvalid, $"Character {character.CharacterId} cannot use weapon {masterWeaponId}.");
        }
    }

    private static long DefaultWeaponOf(CharacterRecord character, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.GetCharacter(character.MasterCharacterId).MasterWeaponId;

    private IReadOnlyList<PlayerWeapon> KeepWeapons(IEnumerable<long> masterWeaponIds, DateTimeOffset now)
    {
        List<PlayerWeapon> kept = [];
        foreach (var masterWeaponId in masterWeaponIds.Where(masterWeaponId => masterWeaponId != 0).Distinct())
        {
            var weapon = Weapons.FirstOrDefault(owned => owned.MasterWeaponId == masterWeaponId) ?? new PlayerWeapon(masterWeaponId, now);
            if (_weapons.All(stored => stored.MasterWeaponId != masterWeaponId))
            {
                _weapons.Add(weapon);
            }

            kept.Add(weapon);
        }

        return kept;
    }
}
