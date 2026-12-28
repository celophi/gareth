using Gareth.Domain.Characters;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Parties;

public sealed class PartyBook(
    IReadOnlyList<Party>? parties,
    int selectedPartyId,
    IReadOnlyList<MultiParty>? multiParties = null,
    int selectedMultiPartyId = PartyBook.StarterPartyId,
    IReadOnlyList<SupportPartySlot>? supportSlots = null,
    IReadOnlyList<RankingParty>? rankingParties = null)
{
    public const int MaxCount = 7;
    public const int SlotCount = 3;
    public const int StarterPartyId = 1;
    public const int MultiMaxCount = 5;
    public const int MultiSlotCount = 3;
    public const int FirstSupportAttribute = 1;
    public const int SupportAttributeCount = 9;

    private List<Party>? _parties = parties is null ? null : [.. parties];
    private List<MultiParty>? _multiParties = multiParties is null ? null : [.. multiParties];
    private List<SupportPartySlot>? _supportSlots = supportSlots is null ? null : [.. supportSlots];
    private List<RankingParty> _rankingParties = [.. rankingParties ?? []];

    public static PartyBook Starter => new(null, StarterPartyId);

    public IReadOnlyList<Party>? Parties => _parties;

    public IReadOnlyList<MultiParty>? MultiParties => _multiParties;

    public IReadOnlyList<SupportPartySlot>? SupportSlots => _supportSlots;

    public IReadOnlyList<RankingParty> RankingParties => _rankingParties;

    public int SelectedPartyId { get; private set; } = selectedPartyId;

    public int SelectedMultiPartyId { get; private set; } = selectedMultiPartyId;

    public long SelectedTitleId => (PartiesOrStarter().FirstOrDefault(party => party.PartyId == SelectedPartyId) ?? PartiesOrStarter()[0]).MasterUserTitleId;

    internal IReadOnlyList<Party> PartiesOrStarter() => _parties is { Count: > 0 } ? _parties : StarterParties();

    internal IReadOnlyList<MultiParty> MultiPartiesOrStarter() => _multiParties is { Count: > 0 } ? _multiParties : StarterMultiParties();

    internal IReadOnlyList<SupportPartySlot> SupportSlotsOrStarter() =>
        _supportSlots is { Count: > 0 } ? _supportSlots : StarterSupportSlots();

    internal IReadOnlyList<QuestPartyMember> Members(IReadOnlyList<CharacterRecord> characters)
    {
        var party = PartiesOrStarter().FirstOrDefault(p => p.PartyId == SelectedPartyId) ?? PartiesOrStarter()[0];

        return MembersOf(party.Slots, SlotCount, characters);
    }

    internal IReadOnlyList<QuestPartyMember> CoopMembers(IReadOnlyList<CharacterRecord> characters)
    {
        return MembersOf([.. SelectedMultiParty().Slots.Select(slot => new PartySlot(slot.CharacterId, string.Empty, 0, 0))], MultiSlotCount, characters);
    }

    internal MultiParty SelectedMultiParty() =>
        MultiPartiesOrStarter().FirstOrDefault(party => party.PartyId == SelectedMultiPartyId) ?? MultiPartiesOrStarter()[0];

    internal IReadOnlyList<RankingParty> RankingPartiesOf(EventMasterInfo rankingEvent)
    {
        var stored = _rankingParties.Where(party => party.MasterQuestEpisodeId == rankingEvent.MasterQuestEpisodeId).ToList();

        return [
            .. StarterRankingParties(rankingEvent, selects: !stored.Any(party => party.IsSelected))
                .Select(starter => stored.FirstOrDefault(party => party.PartyId == starter.PartyId) is { } party
                    ? party with { Slots = SlotsOf(party.Slots, rankingEvent) }
                    : starter),
        ];
    }

    internal RankingParty SelectedRankingParty(EventMasterInfo rankingEvent)
    {
        var parties = RankingPartiesOf(rankingEvent);

        return parties.FirstOrDefault(party => party.IsSelected) ?? parties[0];
    }

    internal IReadOnlyList<QuestPartyMember> RankingMembers(EventMasterInfo rankingEvent, IReadOnlyList<CharacterRecord> characters) =>
        MembersOf(SelectedRankingParty(rankingEvent).Slots, SlotCount, characters);

    internal IReadOnlyList<RankingParty> SetRanking(IReadOnlyList<RankingParty> parties, Func<long, EventMasterInfo?> rankingEventOf)
    {
        List<RankingParty> changed = [];
        foreach (var group in parties.GroupBy(party => party.MasterQuestEpisodeId))
        {
            var rankingEvent = rankingEventOf(group.Key)
                ?? throw new GameException(GameErrorType.PartyNotFound, $"Episode {group.Key} has no ranking parties.");
            var merged = RankingPartiesOf(rankingEvent).ToDictionary(party => party.PartyId);
            var incoming = group.Where(party => merged.ContainsKey(party.PartyId)).ToList();
            var selectedId = incoming.LastOrDefault(party => party.IsSelected)?.PartyId
                ?? merged.Values.FirstOrDefault(party => party.IsSelected)?.PartyId
                ?? StarterPartyId;
            foreach (var party in incoming)
            {
                merged[party.PartyId] = party with { Slots = SlotsOf(party.Slots, rankingEvent) };
            }

            var saved = merged.Values
                .Select(party => party with { IsSelected = party.PartyId == selectedId })
                .OrderBy(party => party.PartyId)
                .ToList();
            _rankingParties = [.. _rankingParties.Where(party => party.MasterQuestEpisodeId != group.Key), .. saved];
            changed.AddRange(saved);
        }

        return changed;
    }

    internal RankingParty RecommendRanking(
        EventMasterInfo rankingEvent,
        int partyId,
        int attributeType,
        IReadOnlyList<CharacterRecord> characters,
        IMasterDataProvider masterDataProvider)
    {
        var picks = Strongest(attributeType, characters, masterDataProvider, rankingEvent.IsFullParty ? SlotCount * 2 : SlotCount);
        var current = RankingPartiesOf(rankingEvent).FirstOrDefault(party => party.PartyId == partyId)
            ?? throw new GameException(GameErrorType.PartyNotFound, $"Ranking party {partyId} doesn't exist.");

        string IdAt(int index) => index < picks.Count ? picks[index].CharacterId : string.Empty;

        var party = current with
        {
            Slots = [.. Enumerable.Range(0, SlotCount).Select(slot => new PartySlot(IdAt(slot), IdAt(slot + SlotCount), 0, 0))],
            Score = 0,
        };
        SetRanking([party], _ => rankingEvent);

        return RankingPartiesOf(rankingEvent).First(saved => saved.PartyId == partyId);
    }

    internal void Set(IReadOnlyList<Party> parties, int? selectedPartyId)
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

    internal void SetMulti(IReadOnlyList<MultiParty> parties, int? selectedPartyId)
    {
        var merged = MultiPartiesOrStarter().ToDictionary(party => party.PartyId);
        foreach (var party in parties.Where(party => party.PartyId is > 0 and <= MultiMaxCount))
        {
            merged[party.PartyId] = party;
        }

        _multiParties = [.. merged.Values.OrderBy(party => party.PartyId)];

        if (selectedPartyId is > 0 && merged.ContainsKey(selectedPartyId.Value))
        {
            SelectedMultiPartyId = selectedPartyId.Value;
        }
    }

    internal void SetSupport(IReadOnlyList<SupportPartySlot> slots)
    {
        var merged = SupportSlotsOrStarter().ToDictionary(slot => slot.Attribute);
        foreach (var slot in slots.Where(slot => merged.ContainsKey(slot.Attribute) && !string.IsNullOrEmpty(slot.CharacterId)))
        {
            merged[slot.Attribute] = slot;
        }

        _supportSlots = [.. merged.Values.OrderBy(slot => slot.Attribute)];
    }

    internal RecommendedParty Recommend(
        int partyId, int attributeType, IReadOnlyList<CharacterRecord> characters, IMasterDataProvider masterDataProvider)
    {
        var picks = Strongest(attributeType, characters, masterDataProvider, SlotCount * 2);
        var current = PartiesOrStarter().FirstOrDefault(party => party.PartyId == partyId)
            ?? throw new GameException(GameErrorType.PartyNotFound, $"Party {partyId} doesn't exist.");

        string IdAt(int index) => index < picks.Count ? picks[index].CharacterId : string.Empty;

        var party = current with
        {
            Slots = [.. Enumerable.Range(0, SlotCount).Select(slot => new PartySlot(IdAt(slot), IdAt(slot + SlotCount), 0, 0))],
            Score = 0,
        };
        Set([party], null);

        return new RecommendedParty(party, picks);
    }

    internal MultiParty RecommendMulti(
        int partyId, int attributeType, IReadOnlyList<CharacterRecord> characters, IMasterDataProvider masterDataProvider)
    {
        var picks = Strongest(attributeType, characters, masterDataProvider, MultiSlotCount);
        var current = MultiPartiesOrStarter().FirstOrDefault(party => party.PartyId == partyId)
            ?? throw new GameException(GameErrorType.PartyNotFound, $"Co-op party {partyId} doesn't exist.");

        var party = current with
        {
            Slots = [.. Enumerable.Range(0, MultiSlotCount)
                .Select(slot => new MultiPartySlot(slot < picks.Count ? picks[slot].CharacterId : string.Empty, 0))],
            Score = 0,
        };
        SetMulti([party], null);

        return party;
    }

    private static List<CharacterRecord> Strongest(
        int attributeType, IReadOnlyList<CharacterRecord> characters, IMasterDataProvider masterDataProvider, int count)
    {
        var matchesAny = attributeType is <= 0 or >= CharacterMasterInfo.AnyAttribute;

        return [
            .. characters
                .Select(character => (Character: character, Master: masterDataProvider.GetCharacter(character.MasterCharacterId)))
                .Where(pair => pair.Master.CharacterType is CharacterMasterInfo.PlayableType or CharacterMasterInfo.MainCharacterType)
                .Where(pair => matchesAny || pair.Master.Attribute == attributeType)
                .OrderByDescending(pair => pair.Character.Rarity)
                .ThenByDescending(pair => pair.Character.Level)
                .ThenByDescending(pair => pair.Character.LimitBreakCount)
                .ThenBy(pair => pair.Character.CharacterId, StringComparer.Ordinal)
                .DistinctBy(pair => pair.Master.MasterIdentityId == 0 ? pair.Master.MasterCharacterId : pair.Master.MasterIdentityId)
                .Take(count)
                .Select(pair => pair.Character),
        ];
    }

    private static IReadOnlyList<PartySlot> SlotsOf(IReadOnlyList<PartySlot> slots, EventMasterInfo rankingEvent) =>
        [
            .. Enumerable.Range(0, SlotCount)
                .Select(index => index < slots.Count ? slots[index] : new PartySlot(string.Empty, string.Empty, 0, 0))
                .Select(slot => rankingEvent.IsFullParty ? slot : slot with { SubCharacterId = string.Empty, SubScore = 0 }),
        ];

    private static IReadOnlyList<QuestPartyMember> MembersOf(
        IReadOnlyList<PartySlot> slots, int slotCount, IReadOnlyList<CharacterRecord> characters)
    {
        QuestPartyMember Member(string? characterId) =>
            characters.FirstOrDefault(c => !string.IsNullOrEmpty(characterId) && c.CharacterId == characterId) is { } c
                ? new QuestPartyMember(c.CharacterId, c.MasterCharacterId, c.Exp, c.Rarity, c.Level)
                : QuestPartyMember.Empty;

        return [
            .. Enumerable.Range(0, slotCount)
                .Select(index => index < slots.Count ? slots[index] : null)
                .SelectMany(slot => new[] { Member(slot?.MainCharacterId), Member(slot?.SubCharacterId) }),
        ];
    }

    private static IReadOnlyList<RankingParty> StarterRankingParties(EventMasterInfo rankingEvent, bool selects) =>
        [
            .. Enumerable.Range(1, MaxCount).Select(partyId => new RankingParty(
                rankingEvent.MasterQuestEpisodeId,
                partyId,
                [
                    .. Enumerable.Range(0, SlotCount)
                        .Select(slot => new PartySlot(slot == 0 ? StarterRoster.AvatarCharacterId : string.Empty, string.Empty, 0, 0)),
                ],
                [],
                0,
                0,
                selects && partyId == StarterPartyId,
                0)),
        ];

    private static IReadOnlyList<Party> StarterParties() =>
        Enumerable.Range(1, MaxCount)
            .Select(partyId => new Party(
                partyId,
                Enumerable.Range(0, SlotCount)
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

    private static IReadOnlyList<MultiParty> StarterMultiParties() =>
        Enumerable.Range(1, MultiMaxCount)
            .Select(partyId => new MultiParty(
                partyId,
                Enumerable.Range(0, MultiSlotCount)
                    .Select(slot => new MultiPartySlot(slot == 0 ? StarterRoster.AvatarCharacterId : string.Empty, 0))
                    .ToList(),
                [],
                0,
                0,
                0))
            .ToList();

    private static IReadOnlyList<SupportPartySlot> StarterSupportSlots() =>
        Enumerable.Range(FirstSupportAttribute, SupportAttributeCount)
            .Select(attribute => new SupportPartySlot(attribute, StarterRoster.AvatarCharacterId, 0))
            .ToList();
}
