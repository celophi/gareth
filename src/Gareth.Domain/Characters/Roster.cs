using Gareth.Domain.Inventories;
using Gareth.Domain.ManaBoards;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Characters;

public sealed class Roster(
    IEnumerable<CharacterRecord> characters,
    IEnumerable<CharacterProgress> starterProgress,
    int sequence,
    IEnumerable<PlayerWeapon> keptWeapons,
    IEnumerable<ManaBoard> manaBoards,
    long companionMasterCharacterId)
{
    public const int StarterSequence = 2;

    public const string IdPrefix = "c";

    private static readonly string[] StarterCharacterIds =
        [StarterRoster.AvatarCharacterId, StarterRoster.CompanionCharacterId, StarterRoster.SecondCompanionCharacterId];

    private readonly List<CharacterRecord> _characters = [.. characters];
    private readonly Dictionary<string, CharacterProgress> _starterProgress = starterProgress.ToDictionary(progress => progress.CharacterId);
    private readonly List<PlayerWeapon> _keptWeapons = [.. keptWeapons];
    private readonly Dictionary<string, IReadOnlyList<long>> _manaBoards =
        manaBoards.ToDictionary(board => board.CharacterId, board => board.UnlockedPanelIds);

    public static Roster Empty => new([], [], StarterSequence, [], [], StarterRoster.HoneycombMasterCharacterId);

    public IReadOnlyList<CharacterRecord> Characters => _characters;

    public IReadOnlyCollection<CharacterProgress> StarterProgress => _starterProgress.Values;

    public int Sequence { get; private set; } = sequence;

    public long CompanionMasterCharacterId { get; } = companionMasterCharacterId;

    public IReadOnlyList<PlayerWeapon> KeptWeapons => _keptWeapons;

    public IReadOnlyList<ManaBoard> ManaBoards => [.. _manaBoards.Select(board => new ManaBoard(board.Key, board.Value))];

    internal IReadOnlyList<CharacterRecord> All(Gender gender, DateTimeOffset registeredAt) =>
        [
            .. new[]
                {
                    StarterRoster.Avatar(gender, registeredAt),
                    StarterRoster.Companion(CompanionMasterCharacterId, registeredAt),
                    StarterRoster.SecondCompanion(registeredAt),
                }
                .Select(WithProgress)
                .Concat(_characters)
                .Select(character => character with { ManaBoardPanelIds = _manaBoards.GetValueOrDefault(character.CharacterId, []) }),
        ];

    internal CharacterRecord Of(string characterId, Gender gender, DateTimeOffset registeredAt) =>
        All(gender, registeredAt).FirstOrDefault(character => character.CharacterId == characterId)
            ?? throw new GameException(GameErrorType.CharacterNotFound);

    internal IReadOnlyList<PlayerWeapon> Weapons(Gender gender, DateTimeOffset registeredAt) =>
        [
            .. All(gender, registeredAt)
                .Where(character => character.MasterWeaponId != 0)
                .Select(character => new PlayerWeapon(character.MasterWeaponId, character.RegisteredAt))
                .Concat(_keptWeapons)
                .GroupBy(weapon => weapon.MasterWeaponId)
                .Select(weapons => weapons.MinBy(weapon => weapon.RegisteredAt)!),
        ];

    internal CharacterRecord Add(long masterCharacterId, int rarity, long masterWeaponId, DateTimeOffset at)
    {
        Sequence += 1;
        var character = new CharacterRecord($"{IdPrefix}{Sequence:D8}", masterCharacterId, rarity, 1, 0, masterWeaponId, at);
        _characters.Add(character);

        return character;
    }

    internal static int ExpOfTomes(string characterId, IReadOnlyList<Balance> tomes, IMasterDataProvider masterDataProvider)
    {
        var exp = 0;
        foreach (var tome in tomes.Where(tome => tome.Quantity > 0))
        {
            var value = masterDataProvider.CharacterExpItemValueOf(tome.MasterId);
            if (value <= 0)
            {
                throw new GameException(GameErrorType.CharacterRefineInvalid, $"Item {tome.MasterId} is not an experience tome.");
            }

            exp += value * tome.Quantity;
        }

        return exp != 0
            ? exp
            : throw new GameException(GameErrorType.CharacterRefineInvalid, $"Character {characterId} was given no tomes.");
    }

    internal void GainExp(CharacterRecord character, int exp, IMasterDataProvider masterDataProvider)
    {
        var levels = new CharacterLevels(
            masterDataProvider.CharacterLevelExpOf(masterDataProvider.GetCharacter(character.MasterCharacterId).MasterCharacterLevelGroupId));
        if (levels.IsEmpty)
        {
            return;
        }

        var cap = LevelCapOf(character, masterDataProvider);
        var newExp = Math.Max(character.Exp, Math.Min(character.Exp + exp, levels.TotalExpOf(cap > 0 ? cap : levels.MaxLevel)));

        Save(character with { Exp = newExp, Level = Math.Max(character.Level, levels.LevelOf(newExp)) });
    }

    internal static int LevelCapOf(CharacterRecord character, IMasterDataProvider masterDataProvider)
    {
        var cap = (int)masterDataProvider.DefineValueOf($"{Defines.CharacterMaxLevelOfRarity}{character.Rarity}");
        var maxRarity = masterDataProvider.DefineValueOf(Defines.CharacterMaxRarity);
        var isAwakened = maxRarity > 0 && character.Rarity > maxRarity;

        return cap == 0 || isAwakened
            ? cap
            : cap + (character.LimitBreakCount * (int)masterDataProvider.DefineValueOf(Defines.CharacterLimitBreakUpLevel));
    }

    internal static bool IsStarter(string characterId) => StarterCharacterIds.Contains(characterId);

    internal void Grow(CharacterRecord character, int rarity, int limitBreakCount) =>
        Save(character with { Rarity = rarity, LimitBreakCount = limitBreakCount });

    internal void Awaken(CharacterRecord character, int rarity, IMasterDataProvider masterDataProvider)
    {
        var awakened = character with { Rarity = rarity };
        var level = LevelCapOf(awakened, masterDataProvider);
        var levels = new CharacterLevels(
            masterDataProvider.CharacterLevelExpOf(masterDataProvider.GetCharacter(character.MasterCharacterId).MasterCharacterLevelGroupId));

        Save(level == 0 || levels.IsEmpty ? awakened : awakened with { Level = level, Exp = levels.TotalExpOf(level) });
    }

    internal void Remove(IReadOnlyCollection<string> characterIds)
    {
        _ = _characters.RemoveAll(character => characterIds.Contains(character.CharacterId));
        foreach (var characterId in characterIds)
        {
            _ = _manaBoards.Remove(characterId);
        }
    }

    internal static IReadOnlyList<Balance> StatusItemsAfter(CharacterRecord character, IReadOnlyList<Balance> serums, IMasterDataProvider masterDataProvider)
    {
        var limits = masterDataProvider.StatusWaterLimitOf(masterDataProvider.GetCharacter(character.MasterCharacterId).MasterCharacterStatusWaterLimitId);
        var totals = character.StatusItems.ToDictionary(item => item.MasterId, item => item.Quantity);

        foreach (var serum in serums.Where(serum => serum.Quantity > 0))
        {
            var item = masterDataProvider.FindStatusWaterItem(serum.MasterId)
                ?? throw new GameException(GameErrorType.CharacterRefineInvalid, $"Item {serum.MasterId} is not a stat serum.");
            var most = item.StatusType >= 1 && item.StatusType <= limits.Count && item.Value > 0 ? limits[item.StatusType - 1] / item.Value : 0;
            var total = totals.GetValueOrDefault(serum.MasterId) + serum.Quantity;

            if (total > most)
            {
                throw new GameException(
                    GameErrorType.CharacterStatusLimitReached,
                    $"Character {character.CharacterId} can take {most} of serum {serum.MasterId}; it has {total - serum.Quantity} and is given {serum.Quantity}.");
            }

            totals[serum.MasterId] = total;
        }

        if (totals.Count == character.StatusItems.Count && totals.All(total => character.StatusItems.Contains(new Balance(total.Key, total.Value))))
        {
            throw new GameException(GameErrorType.CharacterRefineInvalid, $"Character {character.CharacterId} was given no serums.");
        }

        return [.. totals.OrderBy(total => total.Key).Select(total => new Balance(total.Key, total.Value))];
    }

    internal void SetStatusItems(CharacterRecord character, IReadOnlyList<Balance> statusItems) =>
        Save(character with { StatusItems = statusItems });

    internal IReadOnlyList<string> SetCharacters(
        IReadOnlyList<CharacterChange> changes, Gender gender, DateTimeOffset registeredAt, IMasterDataProvider masterDataProvider)
    {
        List<string> changedIds = [];
        foreach (var change in changes)
        {
            var character = Of(change.CharacterId, gender, registeredAt);
            var masterWeaponId = change.MasterWeaponId ?? character.MasterWeaponId;
            if (masterWeaponId != character.MasterWeaponId)
            {
                EnsureWearable(character, masterWeaponId, gender, registeredAt, masterDataProvider);
                KeepWeapons([character.MasterWeaponId], character.RegisteredAt, gender, registeredAt);
            }

            Save(character with
            {
                MasterWeaponId = masterWeaponId,
                StrategyIds = [.. change.StrategyIds ?? character.StrategyIds],
                IsLocked = change.IsLocked ?? character.IsLocked,
            });
            changedIds.Add(character.CharacterId);
        }

        foreach (var characterId in changedIds.ToList())
        {
            var wearer = Of(characterId, gender, registeredAt);
            if (wearer.MasterWeaponId == DefaultWeaponOf(wearer, masterDataProvider))
            {
                continue;
            }

            foreach (var other in All(gender, registeredAt).Where(other => other.CharacterId != characterId && other.MasterWeaponId == wearer.MasterWeaponId))
            {
                Save(other with { MasterWeaponId = DefaultWeaponOf(other, masterDataProvider) });
                changedIds.Add(other.CharacterId);
            }
        }

        return [.. changedIds.Distinct()];
    }

    internal IReadOnlyList<PlayerWeapon> KeepWeapons(IEnumerable<long> masterWeaponIds, DateTimeOffset now, Gender gender, DateTimeOffset registeredAt)
    {
        List<PlayerWeapon> kept = [];
        foreach (var masterWeaponId in masterWeaponIds.Where(masterWeaponId => masterWeaponId != 0).Distinct())
        {
            var weapon = Weapons(gender, registeredAt).FirstOrDefault(owned => owned.MasterWeaponId == masterWeaponId) ?? new PlayerWeapon(masterWeaponId, now);
            if (_keptWeapons.All(stored => stored.MasterWeaponId != masterWeaponId))
            {
                _keptWeapons.Add(weapon);
            }

            kept.Add(weapon);
        }

        return kept;
    }

    internal static IReadOnlyList<ManaBoardPanelMasterInfo> RequestedPanels(
        IReadOnlyCollection<long> masterManaBoardPanelIds, IReadOnlyList<ManaBoardPanelMasterInfo> board)
    {
        List<ManaBoardPanelMasterInfo> requested =
            [.. board.Where(panel => masterManaBoardPanelIds.Contains(panel.MasterManaBoardPanelId))];

        return requested.Count == 0 || requested.Count != masterManaBoardPanelIds.Distinct().Count()
            ? throw new GameException(GameErrorType.ManaBoardPanelInvalid)
            : requested;
    }

    internal static IReadOnlyList<ManaBoardPanelMasterInfo> LockedPanels(
        CharacterRecord character, IReadOnlyList<ManaBoardPanelMasterInfo> requested, IReadOnlyList<ManaBoardPanelMasterInfo> board)
    {
        List<ManaBoardPanelMasterInfo> locked =
            [.. requested.Where(panel => !character.ManaBoardPanelIds.Contains(panel.MasterManaBoardPanelId))];

        if (locked.Count > 0)
        {
            EnsureCanUnlock(character, UnlockedAfter(character, locked), board, locked);
        }

        return locked;
    }

    internal void UnlockPanels(CharacterRecord character, IReadOnlyList<ManaBoardPanelMasterInfo> locked) =>
        _manaBoards[character.CharacterId] = UnlockedAfter(character, locked);

    private static List<long> UnlockedAfter(CharacterRecord character, IReadOnlyList<ManaBoardPanelMasterInfo> locked) =>
        [.. character.ManaBoardPanelIds.Union(locked.Select(panel => panel.MasterManaBoardPanelId))];

    private static void EnsureCanUnlock(
        CharacterRecord character,
        IReadOnlyCollection<long> unlockedPanelIds,
        IReadOnlyList<ManaBoardPanelMasterInfo> board,
        IReadOnlyList<ManaBoardPanelMasterInfo> panels)
    {
        if (panels.Any(panel => panel.RequiredLevel > character.Level || panel.RequiredRarity > character.Rarity))
        {
            throw new GameException(GameErrorType.ManaBoardPanelUnavailable);
        }

        var isChainBroken = panels.Any(panel => board.Any(earlier =>
            earlier.StatusType == panel.StatusType
            && earlier.SortOrder < panel.SortOrder
            && !unlockedPanelIds.Contains(earlier.MasterManaBoardPanelId)));

        if (isChainBroken)
        {
            throw new GameException(GameErrorType.ManaBoardPanelUnavailable);
        }
    }

    private void EnsureWearable(
        CharacterRecord character, long masterWeaponId, Gender gender, DateTimeOffset registeredAt, IMasterDataProvider masterDataProvider)
    {
        var master = masterDataProvider.GetCharacter(character.MasterCharacterId);
        if (masterWeaponId == master.MasterWeaponId)
        {
            return;
        }

        var weapon = masterDataProvider.FindWeapon(masterWeaponId);
        var defaultWeapon = masterDataProvider.FindWeapon(master.MasterWeaponId);
        var isOwned = Weapons(gender, registeredAt).Any(owned => owned.MasterWeaponId == masterWeaponId);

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

    private void Save(CharacterRecord character)
    {
        if (StarterCharacterIds.Contains(character.CharacterId))
        {
            _starterProgress[character.CharacterId] = new CharacterProgress(
                character.CharacterId, character.Level, character.Exp, character.StatusItems)
            {
                MasterWeaponId = character.MasterWeaponId,
                StrategyIds = character.StrategyIds,
                IsLocked = character.IsLocked,
                Rarity = character.Rarity,
                LimitBreakCount = character.LimitBreakCount,
            };

            return;
        }

        var index = _characters.FindIndex(stored => stored.CharacterId == character.CharacterId);
        _characters[index] = character with { ManaBoardPanelIds = [] };
    }

    private CharacterRecord WithProgress(CharacterRecord starter) =>
        _starterProgress.TryGetValue(starter.CharacterId, out var progress)
            ? starter with
            {
                Level = progress.Level,
                Exp = progress.Exp,
                StatusItems = progress.StatusItems,
                MasterWeaponId = progress.MasterWeaponId != 0 ? progress.MasterWeaponId : starter.MasterWeaponId,
                StrategyIds = progress.StrategyIds,
                IsLocked = progress.IsLocked,
                Rarity = progress.Rarity != 0 ? progress.Rarity : starter.Rarity,
                LimitBreakCount = progress.LimitBreakCount,
            }
            : starter;
}
