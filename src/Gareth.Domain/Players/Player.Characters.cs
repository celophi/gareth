using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    private const string MaxLevelDefine = "character.max_level_rarity_";

    private static readonly string[] StarterCharacterIds =
        [StarterRoster.AvatarCharacterId, StarterRoster.CompanionCharacterId, StarterRoster.SecondCompanionCharacterId];

    public IReadOnlyCollection<CharacterProgress> StarterProgress => _starterProgress.Values;

    public CharacterRefine RefineCharacter(string characterId, IReadOnlyList<Balance> tomes, IMasterDataProvider masterDataProvider)
    {
        var character = CharacterOf(characterId);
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

        if (exp == 0)
        {
            throw new GameException(GameErrorType.CharacterRefineInvalid, $"Character {characterId} was given no tomes.");
        }

        SpendItems(tomes);
        GainExp(character, exp, masterDataProvider);

        return new CharacterRefine(this, CharacterOf(characterId), [.. tomes.Select(tome => tome.MasterId).Distinct().Select(Items.Of)]);
    }

    public CharacterRefine RefineCharacterStatus(string characterId, IReadOnlyList<Balance> serums, IMasterDataProvider masterDataProvider)
    {
        var character = CharacterOf(characterId);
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
                    $"Character {characterId} can take {most} of serum {serum.MasterId}; it has {total - serum.Quantity} and is given {serum.Quantity}.");
            }

            totals[serum.MasterId] = total;
        }

        if (totals.Count == character.StatusItems.Count && totals.All(total => character.StatusItems.Contains(new Balance(total.Key, total.Value))))
        {
            throw new GameException(GameErrorType.CharacterRefineInvalid, $"Character {characterId} was given no serums.");
        }

        SpendItems(serums);
        SaveCharacter(character with { StatusItems = [.. totals.OrderBy(total => total.Key).Select(total => new Balance(total.Key, total.Value))] });

        return new CharacterRefine(this, CharacterOf(characterId), [.. serums.Select(serum => serum.MasterId).Distinct().Select(Items.Of)]);
    }

    private IReadOnlyList<CharacterRecord> GrowParty(int exp, IMasterDataProvider masterDataProvider)
    {
        List<string> characterIds =
            [.. PartyCharacters().Select(member => member.CharacterId).Where(characterId => !string.IsNullOrEmpty(characterId)).Distinct()];

        foreach (var characterId in characterIds)
        {
            GainExp(CharacterOf(characterId), exp, masterDataProvider);
        }

        return [.. characterIds.Select(CharacterOf)];
    }

    private void GainExp(CharacterRecord character, int exp, IMasterDataProvider masterDataProvider)
    {
        var levels = new CharacterLevels(
            masterDataProvider.CharacterLevelExpOf(masterDataProvider.GetCharacter(character.MasterCharacterId).MasterCharacterLevelGroupId));
        if (levels.IsEmpty)
        {
            return;
        }

        var cap = (int)masterDataProvider.DefineValueOf($"{MaxLevelDefine}{character.Rarity}");
        var newExp = Math.Max(character.Exp, Math.Min(character.Exp + exp, levels.TotalExpOf(cap > 0 ? cap : levels.MaxLevel)));

        SaveCharacter(character with { Exp = newExp, Level = Math.Max(character.Level, levels.LevelOf(newExp)) });
    }

    private void SpendItems(IReadOnlyList<Balance> items)
    {
        if (!Items.TrySpend(items))
        {
            throw new GameException(GameErrorType.ItemsInsufficient);
        }
    }

    private void SaveCharacter(CharacterRecord character)
    {
        if (StarterCharacterIds.Contains(character.CharacterId))
        {
            _starterProgress[character.CharacterId] = new CharacterProgress(
                character.CharacterId, character.Level, character.Exp, character.StatusItems)
            {
                MasterWeaponId = character.MasterWeaponId,
                StrategyIds = character.StrategyIds,
                IsLocked = character.IsLocked,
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
            }
            : starter;
}
