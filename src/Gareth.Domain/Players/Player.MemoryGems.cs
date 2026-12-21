using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<MemoryGemRecord> MemoryGems => _memoryGemCase.Gems;

    public int MemoryGemSeq => _memoryGemCase.Sequence;

    public string MemoryGemIdOf(string characterId) => _memoryGemCase.IdWornBy(characterId);

    public MemoryGemRecord MemoryGemOf(string memoryGemId) => _memoryGemCase.GemOf(memoryGemId);

    public MemoryGemRecord SetMemoryGemLock(string memoryGemId, bool isLocked) => _memoryGemCase.SetLock(memoryGemId, isLocked);

    public MemoryGemChange EquipMemoryGems(
        IReadOnlyList<(string CharacterId, string MemoryGemId)> characters,
        IReadOnlyList<(string MemoryGemId, string CharacterId)> memoryGems)
    {
        foreach (var (characterId, memoryGemId) in characters)
        {
            _ = CharacterOf(characterId);
            _ = memoryGemId.Length > 0 ? _memoryGemCase.GemOf(memoryGemId) : null;
        }

        foreach (var (memoryGemId, characterId) in memoryGems)
        {
            _ = _memoryGemCase.GemOf(memoryGemId);
            _ = characterId.Length > 0 ? CharacterOf(characterId) : null;
        }

        List<(string MemoryGemId, string CharacterId)> wearers =
        [
            .. characters
                .Where(character => character.MemoryGemId.Length == 0)
                .Select(character => (MemoryGemId: MemoryGemIdOf(character.CharacterId), character.CharacterId))
                .Where(worn => worn.MemoryGemId.Length > 0)
                .Select(worn => (worn.MemoryGemId, string.Empty)),
            .. memoryGems,
            .. characters
                .Where(character => character.MemoryGemId.Length > 0)
                .Select(character => (character.MemoryGemId, character.CharacterId)),
        ];

        var changes = _memoryGemCase.ChangeWearers(wearers);
        var characterIds = changes
            .SelectMany(pair => new[] { pair.Before.CharacterId, pair.After.CharacterId })
            .Concat(characters.Select(character => character.CharacterId))
            .Concat(memoryGems.Select(gem => gem.CharacterId))
            .ToHashSet();
        var memoryGemIds = changes
            .Select(pair => pair.After.MemoryGemId)
            .Concat(memoryGems.Select(gem => gem.MemoryGemId))
            .ToHashSet();

        return new MemoryGemChange(
            this,
            [.. AllCharacters().Where(character => characterIds.Contains(character.CharacterId))],
            [.. MemoryGems.Where(gem => memoryGemIds.Contains(gem.MemoryGemId))]);
    }

    public MemoryGemRefine RefineMemoryGem(
        string memoryGemId, IReadOnlyCollection<Balance> items, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var (before, exp, level, lucreCost) = _memoryGemCase.PriceRefine(memoryGemId, items, masterDataProvider);
        _wallet.Pay(items, lucreCost);
        var after = _memoryGemCase.Refine(before, exp, level);

        return new MemoryGemRefine(after, [.. items.Select(item => item.MasterId).Distinct().Select(Items.Of)], _wallet.Lucre)
        {
            Missions = TrackMissions([new MissionCount(MissionTypes.RefineMemoryGem, 1)], masterDataProvider, now),
        };
    }

    public MemoryGemLimitBreak LimitBreakMemoryGem(
        string memoryGemId, IReadOnlyCollection<string> materialIds, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var (before, materials, lucreCost) = _memoryGemCase.PriceLimitBreak(memoryGemId, materialIds, masterDataProvider);
        _wallet.Pay([], lucreCost);

        return new MemoryGemLimitBreak(_memoryGemCase.LimitBreak(before, materials), materials, _wallet.Lucre)
        {
            Missions = TrackMissions([new MissionCount(MissionTypes.LimitBreakMemoryGem, 1)], masterDataProvider, now),
        };
    }

    public MemoryGemSale SellMemoryGems(IReadOnlyCollection<string> memoryGemIds, IMasterDataProvider masterDataProvider)
    {
        var (sold, lucre) = _memoryGemCase.Sell(memoryGemIds, masterDataProvider);
        _wallet.ReceivePoints([new Balance(Balances.LucrePointId, lucre)]);

        return new MemoryGemSale(sold, lucre, _wallet.Lucre);
    }

    private (IReadOnlyList<MemoryGemRecord> Kept, IReadOnlyList<GiftRecord> Held) KeepMemoryGems(
        IEnumerable<Balance> memoryGems, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var limit = MemoryGemLimit(masterDataProvider);
        List<MemoryGemRecord> kept = [];
        List<GiftRecord> held = [];

        foreach (var masterMemoryGemId in memoryGems.SelectMany(gem => Enumerable.Repeat(gem.MasterId, gem.Quantity)))
        {
            if (MemoryGems.Count < limit)
            {
                kept.Add(_memoryGemCase.Add(masterMemoryGemId, now));
            }
            else
            {
                held.Add(_giftBox.Hold(QuestRewardMasterInfo.MemoryGemRewardType, masterMemoryGemId, masterDataProvider, now));
            }
        }

        return (kept, held);
    }
}
