using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed class Player
{
    public const int StarterStamina = 50;
    public const int StarterPartyId = 1;

    public const int PartyMaxCount = 7;
    public const int PartySlotCount = 3;

    private readonly List<long> _completedTutorialIds;
    private readonly List<CharacterRecord> _characters;
    private List<Party>? _parties;
    private readonly Dictionary<long, QuestChapterRecord> _questChapters;
    private readonly Dictionary<long, LotteryRecord> _lotteries;
    private int _characterSeq;

    private Player(
        AccountNumber number,
        PlayerProfile profile,
        IEnumerable<long> completedTutorialIds,
        IEnumerable<CharacterRecord> characters,
        IReadOnlyList<Party>? parties,
        int selectedPartyId,
        IEnumerable<QuestChapterRecord> questChapters,
        IEnumerable<LotteryRecord> lotteries,
        int characterSeq,
        DateTimeOffset registeredAt)
    {
        Number = number;
        Profile = profile;
        _completedTutorialIds = [.. completedTutorialIds];
        _characters = [.. characters];
        _parties = parties is null ? null : [.. parties];
        SelectedPartyId = selectedPartyId;
        _questChapters = questChapters.ToDictionary(chapter => chapter.MasterQuestChapterId);
        _lotteries = lotteries.ToDictionary(lottery => lottery.MasterLotteryId);
        _characterSeq = characterSeq;
        RegisteredAt = registeredAt;
    }

    public AccountNumber Number { get; }

    public UserId UserId => UserId.For(Number);

    public PlayerProfile Profile { get; private set; }

    public IReadOnlyList<long> CompletedTutorialIds => _completedTutorialIds;

    public IReadOnlyList<CharacterRecord> Characters => _characters;

    public IReadOnlyList<Party>? Parties => _parties;

    public int SelectedPartyId { get; private set; }

    public IReadOnlyCollection<QuestChapterRecord> QuestChapters => _questChapters.Values;

    public IReadOnlyCollection<LotteryRecord> Lotteries => _lotteries.Values;

    public int CharacterSeq => _characterSeq;

    public DateTimeOffset RegisteredAt { get; }

    public const long TutorialLotteryId = 6002000101;

    public static Player Enroll(AccountNumber number, DateTimeOffset enrolledAt) =>
        new(number, PlayerProfile.Unnamed, [], [], null, StarterPartyId, [],
            [new LotteryRecord(TutorialLotteryId, 0, enrolledAt, enrolledAt)], 2, enrolledAt);

    public static Player Reconstitute(
        AccountNumber number,
        PlayerProfile profile,
        IEnumerable<long> completedTutorialIds,
        IEnumerable<CharacterRecord> characters,
        IReadOnlyList<Party>? parties,
        int selectedPartyId,
        IEnumerable<QuestChapterRecord> questChapters,
        IEnumerable<LotteryRecord> lotteries,
        int characterSeq,
        DateTimeOffset registeredAt)
    {
        var completed = completedTutorialIds.ToList();
        var lotteryRecords = lotteries.ToList();

        if (lotteryRecords.All(lottery => lottery.MasterLotteryId != TutorialLotteryId))
        {
            var drawCount = completed.Contains(TutorialLotteryStepId) ? 1 : 0;
            lotteryRecords.Add(new LotteryRecord(TutorialLotteryId, drawCount, registeredAt, registeredAt, drawCount));
        }

        return new(
            number, profile, completed, characters, parties, selectedPartyId,
            questChapters, lotteryRecords, characterSeq, registeredAt);
    }

    public const long TutorialLotteryStepId = 14001000012;

    public UserStatus StatusAt(DateTimeOffset now) => new(
        Profile,
        UserRank.Starting,
        Stamina.Full(StarterStamina, now),
        Stamina.Full(StarterStamina, now),
        SelectedPartyId,
        StarterPartyId,
        RegisteredAt);

    public IReadOnlyList<CharacterRecord> AllCharacters() =>
        [StarterRoster.Avatar(Profile.Gender, RegisteredAt), StarterRoster.Companion(RegisteredAt), .. _characters];

    public IReadOnlyList<Party> PartiesOrStarter() => _parties is { Count: > 0 } ? _parties : StarterParties();

    public IReadOnlyList<Party> StarterParties() =>
        Enumerable.Range(1, PartyMaxCount)
            .Select(partyId => new Party(
                partyId,
                Enumerable.Range(0, PartySlotCount)
                    .Select(slot => new PartySlot(
                        slot switch
                        {
                            0 => StarterRoster.AvatarCharacterId,
                            1 when partyId == 1 => StarterRoster.CompanionCharacterId,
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

    public QuestChapterRecord QuestChapterAt(long masterQuestChapterId) =>
        _questChapters.GetValueOrDefault(masterQuestChapterId, QuestChapterRecord.Unplayed(masterQuestChapterId));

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

    public bool HasCharacter(long masterCharacterId) => AllCharacters().Any(c => c.HasMasterCharacter(masterCharacterId));

    public void UpdateProfile(string? name, string? comment, Gender? gender, long? favoriteMasterCharacterId)
    {
        Profile = Profile with
        {
            Name = name ?? Profile.Name,
            Comment = comment ?? Profile.Comment,
            Gender = gender ?? Profile.Gender,
            FavoriteMasterCharacterId = favoriteMasterCharacterId ?? Profile.FavoriteMasterCharacterId,
        };
    }

    public void CompleteTutorials(IEnumerable<long> masterTutorialIds)
    {
        foreach (var id in masterTutorialIds)
        {
            if (!_completedTutorialIds.Contains(id))
            {
                _completedTutorialIds.Add(id);
            }
        }
    }

    public QuestChapterRecord RecordQuestPlay(long masterQuestChapterId, bool cleared, int clearTime)
    {
        var record = QuestChapterAt(masterQuestChapterId);
        var isFirstCleared = cleared && record.ClearCount == 0;
        _questChapters[masterQuestChapterId] = record.Played(cleared, clearTime);

        return _questChapters[masterQuestChapterId];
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

    public CharacterRecord GrantCharacter(long masterCharacterId, int rarity, long masterWeaponId, DateTimeOffset at)
    {
        _characterSeq += 1;
        var character = new CharacterRecord($"c{_characterSeq:D8}", masterCharacterId, rarity, 1, 0, masterWeaponId, at);
        _characters.Add(character);

        return character;
    }

    public LotteryRecord? LotteryOf(long masterLotteryId) => _lotteries.GetValueOrDefault(masterLotteryId);

    public bool HasConfirmedTutorialLottery => LotteryOf(TutorialLotteryId) is { DrawCount: > 0 };

    public LotteryRecord RecordLotteryDraw(long masterLotteryId, DateTimeOffset at)
    {
        if (!_lotteries.TryGetValue(masterLotteryId, out var record))
        {
            record = new LotteryRecord(masterLotteryId, 0, at, at);
        }

        var rerollable = masterLotteryId == TutorialLotteryId && record.DrawCount == 0;

        _lotteries[masterLotteryId] = rerollable ? record : record.DrawnAt(at);

        return _lotteries[masterLotteryId];
    }

    public LotteryRecord ConfirmTutorialLottery(long masterLotteryId, DateTimeOffset at)
    {
        if (!_lotteries.TryGetValue(masterLotteryId, out var record))
        {
            record = new LotteryRecord(masterLotteryId, 0, at, at);
        }

        if (record.DrawCount == 0)
        {
            _lotteries[masterLotteryId] = record.DrawnAt(at);
        }

        return _lotteries[masterLotteryId];
    }

    public override bool Equals(object? obj) => obj is Player other && other.Number == Number;

    public override int GetHashCode() => Number.GetHashCode();
}
