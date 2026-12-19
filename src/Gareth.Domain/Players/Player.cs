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
    private readonly Dictionary<long, LoginBonusRecord> _loginBonuses;
    private readonly Dictionary<long, ExchangeRecord> _exchanges;
    private readonly List<GiftRecord> _gifts;
    private readonly Dictionary<string, CharacterProgress> _starterProgress;
    private readonly List<PlayerWeapon> _weapons;
    private StaminaGauge? _stamina;
    private StaminaGauge? _eventStamina;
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
        PaidQuestDrops? lastPaidQuestDrops,
        IEnumerable<LoginBonusRecord> loginBonuses,
        int gems,
        IEnumerable<ExchangeRecord> exchanges,
        GameRegion region,
        PossessionExtensions extensions,
        IEnumerable<GiftRecord> gifts,
        IEnumerable<CharacterProgress> starterProgress,
        UserRank rank,
        IEnumerable<PlayerWeapon> weapons,
        StaminaGauge? stamina,
        StaminaGauge? eventStamina,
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
        LastPaidQuestDrops = lastPaidQuestDrops;
        _loginBonuses = loginBonuses.ToDictionary(loginBonus => loginBonus.MasterLoginBonusId);
        Gems = gems;
        _exchanges = exchanges.ToDictionary(exchange => exchange.MasterExchangeItemId);
        Region = region;
        Extensions = extensions;
        _gifts = [.. gifts];
        _starterProgress = starterProgress.ToDictionary(progress => progress.CharacterId);
        Rank = rank;
        _weapons = [.. weapons];
        _stamina = stamina;
        _eventStamina = eventStamina;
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

    public PaidQuestDrops? LastPaidQuestDrops { get; private set; }

    public int Gems { get; private set; }

    public GameRegion Region { get; private set; }

    public UserRank Rank { get; private set; }

    public DateTimeOffset RegisteredAt { get; }

    public static Player Enroll(AccountNumber number, DateTimeOffset enrolledAt) =>
        new(number, PlayerProfile.Unnamed, [], [], null, StarterPartyId, [],
            [new LotteryRecord(TutorialLotteryId, 0, enrolledAt, enrolledAt)], 2, [], 0, [], [], [], null, null, [], 0, [], GameRegion.Americas, PossessionExtensions.None, [], [], UserRank.Starting, [], null, null, enrolledAt);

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
        PaidQuestDrops? lastPaidQuestDrops,
        IEnumerable<LoginBonusRecord> loginBonuses,
        int gems,
        IEnumerable<ExchangeRecord> exchanges,
        GameRegion region,
        PossessionExtensions extensions,
        IEnumerable<GiftRecord> gifts,
        IEnumerable<CharacterProgress> starterProgress,
        UserRank rank,
        IEnumerable<PlayerWeapon> weapons,
        StaminaGauge? stamina,
        StaminaGauge? eventStamina,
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
            lastPaidQuestDrops, loginBonuses, gems, exchanges, region, extensions, gifts, starterProgress, rank, weapons, stamina, eventStamina, registeredAt);
    }

    public IReadOnlyList<CharacterRecord> AllCharacters() =>
        [
            .. new[]
                {
                    StarterRoster.Avatar(Profile.Gender, RegisteredAt),
                    StarterRoster.Companion(RegisteredAt),
                    StarterRoster.SecondCompanion(RegisteredAt),
                }
                .Select(WithProgress)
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
