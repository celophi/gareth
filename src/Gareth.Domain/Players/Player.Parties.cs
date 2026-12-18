namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<Party> PartiesOrStarter() => _parties is { Count: > 0 } ? _parties : StarterParties();

    public IReadOnlyList<QuestPartyMember> PartyCharacters()
    {
        var party = PartiesOrStarter().FirstOrDefault(p => p.PartyId == SelectedPartyId) ?? PartiesOrStarter()[0];
        var characters = AllCharacters();

        QuestPartyMember Member(string? characterId) =>
            characters.FirstOrDefault(c => !string.IsNullOrEmpty(characterId) && c.CharacterId == characterId) is { } c
                ? new QuestPartyMember(c.CharacterId, c.MasterCharacterId, c.Exp, c.Rarity, c.Level)
                : QuestPartyMember.Empty;

        return [
            .. Enumerable.Range(0, PartySlotCount)
                .Select(index => index < party.Slots.Count ? party.Slots[index] : null)
                .SelectMany(slot => new[] { Member(slot?.MainCharacterId), Member(slot?.SubCharacterId) }),
        ];
    }

    public void SetParties(IReadOnlyList<Party> parties, int? selectedPartyId)
    {
        var merged = PartiesOrStarter().ToDictionary(party => party.PartyId);
        foreach (var party in parties)
        {
            merged[party.PartyId] = party;
        }

        _parties = [.. merged.Values.OrderBy(party => party.PartyId)];

        if (selectedPartyId is > 0 && merged.ContainsKey(selectedPartyId.Value))
        {
            SelectedPartyId = selectedPartyId.Value;
        }
    }

    private static IReadOnlyList<Party> StarterParties() =>
        Enumerable.Range(1, PartyMaxCount)
            .Select(partyId => new Party(
                partyId,
                Enumerable.Range(0, PartySlotCount)
                    .Select(slot => new PartySlot(
                        slot switch
                        {
                            0 => StarterRoster.AvatarCharacterId,
                            _ => string.Empty,
                        },
                        string.Empty,
                        0,
                        0))
                    .ToList(),
                [],
                0,
                0,
                0))
            .ToList();
}
