namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<Party> PartiesOrStarter() => _partyBook.PartiesOrStarter();

    public IReadOnlyList<QuestPartyMember> PartyCharacters() => _partyBook.Members(AllCharacters());

    public void SetParties(IReadOnlyList<Party> parties, int? selectedPartyId) => _partyBook.Set(parties, selectedPartyId);
}
