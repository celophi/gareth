using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int StarterStamina = 50;
    public const int StarterPartyId = 1;

    public const int PartyMaxCount = 7;
    public const int PartySlotCount = 3;

    public const long TutorialLotteryId = 6002000101;

    public const long TutorialLotteryStepId = 14001000012;

    private readonly List<long> _completedTutorialIds;
    private readonly List<CharacterRecord> _characters;
    private List<Party>? _parties;
    private readonly Dictionary<long, QuestChapterRecord> _questChapters;
    private readonly Dictionary<long, LotteryRecord> _lotteries;
    private readonly List<EquipmentRecord> _equipments;
    private readonly Dictionary<string, IReadOnlyList<long>> _manaBoards;
    private int _characterSeq;
    private int _equipmentSeq;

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
        IEnumerable<EquipmentRecord> equipments,
        int equipmentSeq,
        IEnumerable<Balance> items,
        IEnumerable<Balance> points,
        IEnumerable<ManaBoard> manaBoards,
        QuestBattle? questBattle,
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
        _equipments = [.. equipments];
        _equipmentSeq = equipmentSeq;
        Items = new Balances(items, Balances.ItemLimit);
        Points = new Balances(points, Balances.PointLimit);
        _manaBoards = manaBoards.ToDictionary(board => board.CharacterId, board => board.UnlockedPanelIds);
        QuestBattle = questBattle;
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

    public IReadOnlyList<EquipmentRecord> Equipments => _equipments;

    public int EquipmentSeq => _equipmentSeq;

    public Balances Items { get; }

    public Balances Points { get; }

    public IReadOnlyList<ManaBoard> ManaBoards => [.. _manaBoards.Select(board => new ManaBoard(board.Key, board.Value))];

    public QuestBattle? QuestBattle { get; private set; }

    public DateTimeOffset RegisteredAt { get; }

    public static Player Enroll(AccountNumber number, DateTimeOffset enrolledAt) =>
        new(number, PlayerProfile.Unnamed, [], [], null, StarterPartyId, [],
            [new LotteryRecord(TutorialLotteryId, 0, enrolledAt, enrolledAt)], 2, [], 0, [], [], [], null, enrolledAt);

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
        IEnumerable<EquipmentRecord> equipments,
        int equipmentSeq,
        IEnumerable<Balance> items,
        IEnumerable<Balance> points,
        IEnumerable<ManaBoard> manaBoards,
        QuestBattle? questBattle,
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
            questChapters, lotteryRecords, characterSeq, equipments, equipmentSeq, items, points, manaBoards, questBattle,
            registeredAt);
    }

    public UserStatus StatusAt(DateTimeOffset now) => new(
        Profile,
        UserRank.Starting,
        Stamina.Full(StarterStamina, now),
        Stamina.Full(StarterStamina, now),
        SelectedPartyId,
        StarterPartyId,
        RegisteredAt);

    public IReadOnlyList<CharacterRecord> AllCharacters() =>
        [
            .. new[]
                {
                    StarterRoster.Avatar(Profile.Gender, RegisteredAt),
                    StarterRoster.Companion(RegisteredAt),
                    StarterRoster.SecondCompanion(RegisteredAt),
                }
                .Concat(_characters)
                .Select(character => character with { ManaBoardPanelIds = _manaBoards.GetValueOrDefault(character.CharacterId, []) }),
        ];

    public CharacterRecord CharacterOf(string characterId) =>
        AllCharacters().FirstOrDefault(character => character.CharacterId == characterId)
            ?? throw new GameException(GameErrorType.CharacterNotFound);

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

    internal CharacterRecord GrantCharacter(long masterCharacterId, int rarity, long masterWeaponId, DateTimeOffset at)
    {
        _characterSeq += 1;
        var character = new CharacterRecord($"c{_characterSeq:D8}", masterCharacterId, rarity, 1, 0, masterWeaponId, at);
        _characters.Add(character);

        return character;
    }

    public override bool Equals(object? obj) => obj is Player other && other.Number == Number;

    public override int GetHashCode() => Number.GetHashCode();
}
