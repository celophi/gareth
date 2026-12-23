using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Parties;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<Party> PartiesWithPower(IMasterDataProvider masterDataProvider)
    {
        var powerOf = PowerOf(masterDataProvider);
        return [.. PartiesOrStarter().Select(party => WithPower(party, powerOf))];
    }

    public IReadOnlyList<MultiParty> MultiPartiesWithPower(IMasterDataProvider masterDataProvider)
    {
        var powerOf = PowerOf(masterDataProvider);
        return [.. MultiPartiesOrStarter().Select(party => WithPower(party, powerOf))];
    }

    public IReadOnlyList<SupportPartySlot> SupportSlotsWithPower(IMasterDataProvider masterDataProvider)
    {
        var powerOf = PowerOf(masterDataProvider);
        return [.. SupportSlotsOrStarter().Select(slot => slot with { Score = powerOf(slot.CharacterId) ?? slot.Score })];
    }

    public IReadOnlyList<RankingParty> RankingPartiesWithPower(
        IReadOnlyList<RankingParty> parties, IMasterDataProvider masterDataProvider)
    {
        var powerOf = PowerOf(masterDataProvider);
        return [.. parties.Select(party => WithPower(party, powerOf))];
    }

    public Party PartyWithPower(Party party, IMasterDataProvider masterDataProvider) =>
        WithPower(party, PowerOf(masterDataProvider));

    public MultiParty MultiPartyWithPower(MultiParty party, IMasterDataProvider masterDataProvider) =>
        WithPower(party, PowerOf(masterDataProvider));

    public RankingParty RankingPartyWithPower(RankingParty party, IMasterDataProvider masterDataProvider) =>
        WithPower(party, PowerOf(masterDataProvider));

    public long CharacterPowerOf(string characterId, IMasterDataProvider masterDataProvider) =>
        PowerOf(masterDataProvider)(characterId) ?? 0;

    private Func<string, long?> PowerOf(IMasterDataProvider masterDataProvider)
    {
        var characters = AllCharacters().ToDictionary(character => character.CharacterId);
        var equipments = Equipments
            .Where(equipment => equipment.CharacterId.Length > 0)
            .GroupBy(equipment => equipment.CharacterId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<EquipmentRecord>)[.. group]);
        var memoryGems = MemoryGems
            .Where(memoryGem => memoryGem.CharacterId.Length > 0)
            .GroupBy(memoryGem => memoryGem.CharacterId)
            .ToDictionary(group => group.Key, group => group.First());
        Dictionary<string, long?> scores = [];

        return characterId =>
        {
            if (characterId.Length == 0 || !characters.TryGetValue(characterId, out CharacterRecord? character))
            {
                return characterId.Length == 0 ? 0 : null;
            }

            if (!scores.TryGetValue(characterId, out var score))
            {
                var master = masterDataProvider.GetCharacter(character.MasterCharacterId);
                score = master is null || masterDataProvider.FindCharacterStatus(master.MasterCharacterStatusId) is null
                    ? null
                    : CombatPowerCalculator.Calculate(
                        character,
                        equipments.GetValueOrDefault(characterId) ?? [],
                        memoryGems.GetValueOrDefault(characterId),
                        masterDataProvider);
                scores.Add(characterId, score);
            }

            return score;
        };
    }

    private static Party WithPower(Party party, Func<string, long?> powerOf)
    {
        var slots = party.Slots.Select(slot => slot with
        {
            MainScore = powerOf(slot.MainCharacterId) ?? slot.MainScore,
            SubScore = powerOf(slot.SubCharacterId) ?? slot.SubScore,
        }).ToList();
        return party with { Slots = slots, Score = slots.Sum(slot => slot.MainScore + slot.SubScore) };
    }

    private static MultiParty WithPower(MultiParty party, Func<string, long?> powerOf)
    {
        var slots = party.Slots.Select(slot => slot with { Score = powerOf(slot.CharacterId) ?? slot.Score }).ToList();
        return party with { Slots = slots, Score = slots.Sum(slot => slot.Score) };
    }

    private static RankingParty WithPower(RankingParty party, Func<string, long?> powerOf)
    {
        var slots = party.Slots.Select(slot => slot with
        {
            MainScore = powerOf(slot.MainCharacterId) ?? slot.MainScore,
            SubScore = powerOf(slot.SubCharacterId) ?? slot.SubScore,
        }).ToList();
        return party with { Slots = slots, Score = slots.Sum(slot => slot.MainScore + slot.SubScore) };
    }
}
