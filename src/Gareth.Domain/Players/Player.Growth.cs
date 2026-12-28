using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public CharacterGrowth LimitBreakCharacter(
        string characterId, IReadOnlyCollection<string> materialIds, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var target = CharacterOf(characterId);
        var master = masterDataProvider.GetCharacter(target.MasterCharacterId);
        var maxLimitBreak = (int)masterDataProvider.DefineValueOf(Defines.CharacterMaxLimitBreak);

        if (target.LimitBreakCount >= maxLimitBreak)
        {
            throw new GameException(
                GameErrorType.CharacterLimitBreakAtMaximum, $"Character {characterId} has {target.LimitBreakCount} limit breaks.");
        }

        var materials = MaterialsFor(target, materialIds);
        if (target.LimitBreakCount + materials.Count > maxLimitBreak)
        {
            throw new GameException(
                GameErrorType.CharacterMaterialsInvalid,
                $"Character {characterId} has {target.LimitBreakCount} limit breaks and cannot take {materials.Count} more.");
        }

        if (materials.FirstOrDefault(material => !master.CanLimitBreakWith(masterDataProvider.GetCharacter(material.MasterCharacterId))) is { } wrong)
        {
            throw new GameException(
                GameErrorType.CharacterMaterialsInvalid,
                $"Character {wrong.CharacterId} ({wrong.MasterCharacterId}) cannot limit break character {target.MasterCharacterId}.");
        }

        var growth = Consume(
            target,
            materials,
            (int)masterDataProvider.DefineValueOf(Defines.CharacterLimitBreakLucre) * materials.Count,
            [],
            () => _roster.Grow(target, target.Rarity, target.LimitBreakCount + materials.Count));

        RecordMissions(
            new MissionCount(MissionTypes.LimitBreakCharacter, materials.Count),
            new MissionCount(MissionTypes.LimitBreakCharacterIdentity, materials.Count, mission => master.MasterIdentityId != 0 && mission.ConditionA == master.MasterIdentityId));

        return growth;
    }

    public CharacterGrowth EvolveCharacter(
        string characterId, IReadOnlyCollection<string> materialIds, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var target = CharacterOf(characterId);
        var master = masterDataProvider.GetCharacter(target.MasterCharacterId);
        var maxRarity = master.CharacterType == CharacterMasterInfo.EvolveMaterialType
            ? masterDataProvider.DefineValueOf(Defines.CharacterEvolveMaterialMaxRarity)
            : masterDataProvider.DefineValueOf(Defines.CharacterMaxRarity);
        var levelCap = (int)masterDataProvider.DefineValueOf($"{Defines.CharacterMaxLevelOfRarity}{target.Rarity}");

        if (master.CharacterType == CharacterMasterInfo.LimitBreakMaterialType || target.Rarity >= maxRarity || target.Level < levelCap)
        {
            throw new GameException(
                GameErrorType.CharacterEvolveUnavailable,
                $"Character {characterId} is ★{target.Rarity} at level {target.Level}; it evolves at level {levelCap} below ★{maxRarity}.");
        }

        var materials = MaterialsFor(target, materialIds);
        if (materials.Count != target.Rarity)
        {
            throw new GameException(
                GameErrorType.CharacterMaterialsInvalid, $"Character {characterId} needs {target.Rarity} characters to evolve; {materials.Count} were given.");
        }

        if (materials.FirstOrDefault(material => material.Rarity != target.Rarity
                || masterDataProvider.GetCharacter(material.MasterCharacterId).CharacterType
                    is CharacterMasterInfo.MainCharacterType or CharacterMasterInfo.LimitBreakMaterialType) is { } wrong)
        {
            throw new GameException(
                GameErrorType.CharacterMaterialsInvalid,
                $"Character {wrong.CharacterId} ({wrong.MasterCharacterId}, ★{wrong.Rarity}) cannot evolve a ★{target.Rarity} character.");
        }

        var growth = Consume(
            target,
            materials,
            (int)masterDataProvider.DefineValueOf(Defines.CharacterEvolveLucre) * materials.Count,
            [],
            () => _roster.Grow(target, target.Rarity + 1, target.LimitBreakCount));

        RecordMissions(
            new MissionCount(MissionTypes.EvolveCharacter, 1),
            new MissionCount(MissionTypes.EvolveCharacterIdentity, 1, mission => mission.ConditionA == target.MasterCharacterId));

        return growth;
    }

    public CharacterGrowth AwakeCharacter(string characterId, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var target = CharacterOf(characterId);
        var maxRarity = (int)masterDataProvider.DefineValueOf(Defines.CharacterMaxRarity);
        var maxLimitBreak = (int)masterDataProvider.DefineValueOf(Defines.CharacterMaxLimitBreak);
        var levelCap = Roster.LevelCapOf(target, masterDataProvider);
        var panels = masterDataProvider.ManaBoardPanelsOf(target.MasterCharacterId);
        var isBoardComplete = panels.Count > 0 && panels.All(panel => target.ManaBoardPanelIds.Contains(panel.MasterManaBoardPanelId));

        if (target.Rarity != maxRarity || target.LimitBreakCount < maxLimitBreak || target.Level < levelCap || !isBoardComplete)
        {
            throw new GameException(
                GameErrorType.CharacterAwakeUnavailable,
                $"Character {characterId} is ★{target.Rarity}, limit broken {target.LimitBreakCount} times, at level {target.Level} of {levelCap}, "
                + $"with {target.ManaBoardPanelIds.Count} of {panels.Count} mana board panels.");
        }

        var orbs = new Balance(masterDataProvider.DefineValueOf(Defines.CharacterAwakeItem), (int)masterDataProvider.DefineValueOf(Defines.CharacterAwakeItemCount));
        var awakeRarity = (int)masterDataProvider.DefineValueOf(Defines.CharacterAwakeRarity);

        var growth = Consume(
            target,
            [],
            (int)masterDataProvider.DefineValueOf(Defines.CharacterAwakeLucre),
            [orbs],
            () => _roster.Awaken(target, awakeRarity, masterDataProvider));

        RecordMissions(new MissionCount(MissionTypes.AwakeCharacter, 1));

        return growth;
    }

    public CharacterSale SellCharacters(
        IReadOnlyCollection<string> characterIds, IMasterDataProvider masterDataProvider, IRandomProvider randomProvider, DateTimeOffset now)
    {
        List<CharacterRecord> sold = [.. characterIds.Distinct().Select(CharacterOf)];
        var maxCount = (int)masterDataProvider.DefineValueOf(Defines.CharacterSellMaxCount);

        if (sold.Count > maxCount)
        {
            throw new GameException(
                GameErrorType.CharacterSelectionTooLarge, $"{sold.Count} characters were chosen; at most {maxCount} can be sold at once.");
        }

        RefuseRemoving(sold);

        var lucre = sold.Sum(character => masterDataProvider.CharacterSellPriceOf(character.Rarity));
        var maxLucre = masterDataProvider.DefineValueOf(Defines.CharacterSellMaxLucre);
        if (maxLucre > 0)
        {
            lucre = (int)Math.Min(lucre, maxLucre);
        }
        List<QuestRewardMasterInfo> items = [.. sold.SelectMany(character => SellItemsOf(character, masterDataProvider, randomProvider))];
        RemoveCharacters(sold);

        return new CharacterSale(sold, Grant([.. items.Select(item => item.Reward)], lucre, masterDataProvider, now));
    }

    private static IEnumerable<QuestRewardMasterInfo> SellItemsOf(
        CharacterRecord character, IMasterDataProvider masterDataProvider, IRandomProvider randomProvider)
    {
        var master = masterDataProvider.GetCharacter(character.MasterCharacterId);

        foreach (var groupId in new[] { master.MasterSellItemLotteryGroupId1, master.MasterSellItemLotteryGroupId2 }.Where(groupId => groupId != 0))
        {
            var lottery = masterDataProvider.SellItemLotteryOf(groupId);
            var total = lottery.Sum(row => row.Rate);
            if (total <= 0)
            {
                continue;
            }

            var roll = randomProvider.NextInt(total);
            var drawn = lottery.First(row => (roll -= row.Rate) < 0);
            if (masterDataProvider.FindReward(drawn.MasterRewardId) is { } reward)
            {
                yield return reward;
            }
        }
    }

    private List<CharacterRecord> MaterialsFor(CharacterRecord target, IReadOnlyCollection<string> materialIds)
    {
        List<CharacterRecord> materials = [.. materialIds.Distinct().Select(CharacterOf)];

        if (materials.Count == 0 || materials.Count != materialIds.Count || materials.Any(material => material.CharacterId == target.CharacterId))
        {
            throw new GameException(
                GameErrorType.CharacterMaterialsInvalid, $"Character {target.CharacterId} needs other characters, each named once.");
        }

        RefuseRemoving(materials);

        return materials;
    }

    private void RefuseRemoving(IReadOnlyList<CharacterRecord> characters)
    {
        if (characters.FirstOrDefault(character => Roster.IsStarter(character.CharacterId)) is { } starter)
        {
            throw new GameException(GameErrorType.CharacterNotRemovable, $"Character {starter.CharacterId} is one of the starting characters.");
        }

        if (characters.FirstOrDefault(character => character.IsLocked) is { } locked)
        {
            throw new GameException(GameErrorType.CharacterLocked, $"Character {locked.CharacterId} is locked.");
        }

        var partyMemberIds = PartiesOrStarter()
            .SelectMany(party => party.Slots)
            .SelectMany(slot => new[] { slot.MainCharacterId, slot.SubCharacterId })
            .ToHashSet();
        if (characters.FirstOrDefault(character => partyMemberIds.Contains(character.CharacterId)) is { } member)
        {
            throw new GameException(GameErrorType.CharacterInParty, $"Character {member.CharacterId} is in a party.");
        }
    }

    private CharacterGrowth Consume(
        CharacterRecord target, IReadOnlyList<CharacterRecord> materials, int lucre, IReadOnlyList<Balance> items, Action grow)
    {
        _wallet.Pay(items, lucre);
        RemoveCharacters(materials);
        grow();

        return new CharacterGrowth(ViewOf(CharacterOf(target.CharacterId)), _wallet.Lucre, [.. items.Select(item => Items.Of(item.MasterId))]);
    }

    private void RemoveCharacters(IReadOnlyList<CharacterRecord> characters)
    {
        HashSet<string> ids = [.. characters.Select(character => character.CharacterId)];
        _ = _armory.ChangeWearers(equipment => ids.Contains(equipment.CharacterId) ? equipment with { CharacterId = string.Empty } : equipment);
        _ = _memoryGemCase.ChangeWearers([.. MemoryGems.Where(gem => ids.Contains(gem.CharacterId)).Select(gem => (gem.MemoryGemId, string.Empty))]);
        _roster.Remove(ids);
    }
}
