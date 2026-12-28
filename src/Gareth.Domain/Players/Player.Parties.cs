using Gareth.Domain.Parties;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<MultiParty>? MultiParties => _partyBook.MultiParties;

    public int SelectedMultiPartyId => _partyBook.SelectedMultiPartyId;

    public IReadOnlyList<SupportPartySlot>? SupportSlots => _partyBook.SupportSlots;

    public IReadOnlyList<Party> PartiesOrStarter() => _partyBook.PartiesOrStarter();

    public IReadOnlyList<MultiParty> MultiPartiesOrStarter() => _partyBook.MultiPartiesOrStarter();

    public IReadOnlyList<SupportPartySlot> SupportSlotsOrStarter() => _partyBook.SupportSlotsOrStarter();

    public IReadOnlyList<QuestPartyMember> PartyCharacters() => _partyBook.Members(AllCharacters());

    public void SetParties(IReadOnlyList<Party> parties, int? selectedPartyId) => _partyBook.Set(parties, selectedPartyId);

    public void SetMultiParties(IReadOnlyList<MultiParty> parties, int? selectedPartyId) => _partyBook.SetMulti(parties, selectedPartyId);

    public void SetSupportSlots(IReadOnlyList<SupportPartySlot> slots) => _partyBook.SetSupport(slots);

    public RecommendedParty RecommendParty(int partyId, int attributeType, IMasterDataProvider masterDataProvider)
    {
        var recommended = _partyBook.Recommend(partyId, attributeType, AllCharacters(), masterDataProvider);
        return recommended with { Party = WithPower(recommended.Party, PowerOf(masterDataProvider)) };
    }

    public MultiParty RecommendMultiParty(int partyId, int attributeType, IMasterDataProvider masterDataProvider) =>
        WithPower(_partyBook.RecommendMulti(partyId, attributeType, AllCharacters(), masterDataProvider), PowerOf(masterDataProvider));
}
