using Gareth.Domain.Abysses;
using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Exchanges;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Lotteries;
using Gareth.Domain.ManaBoards;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Missions;
using Gareth.Domain.Parties;
using Gareth.Domain.Quests;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;
using Gareth.Domain.Tutorials;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int StarterPartyId = PartyBook.StarterPartyId;

    public const int PartyMaxCount = PartyBook.MaxCount;
    public const int PartySlotCount = PartyBook.SlotCount;

    public const long TutorialLotteryId = LotteryBook.TutorialLotteryId;

    public const long TutorialLotteryStepId = 14001000012;

    private readonly TutorialLog _tutorialLog;
    private readonly Wallet _wallet;
    private readonly Armory _armory;
    private readonly Roster _roster;
    private readonly PartyBook _partyBook;
    private readonly QuestLog _questLog;
    private readonly StaminaBars _staminaBars;
    private readonly GiftBox _giftBox;
    private readonly LotteryBook _lotteryBook;
    private readonly ExchangeLedger _exchangeLedger;
    private readonly LoginBonusCalendar _loginBonusCalendar;
    private readonly MemoryGemCase _memoryGemCase;
    private readonly MissionLog _missionLog;

    private Player(
        AccountNumber number,
        PlayerProfile profile,
        TutorialLog tutorialLog,
        GameRegion region,
        UserRank rank,
        DateTimeOffset registeredAt,
        Wallet wallet,
        Armory armory,
        Roster roster,
        PartyBook partyBook,
        QuestLog questLog,
        StaminaBars staminaBars,
        GiftBox giftBox,
        LotteryBook lotteryBook,
        ExchangeLedger exchangeLedger,
        LoginBonusCalendar loginBonusCalendar,
        MemoryGemCase memoryGemCase,
        MissionLog missionLog)
    {
        Number = number;
        Profile = profile;
        _tutorialLog = tutorialLog;
        Region = region;
        Rank = rank;
        RegisteredAt = registeredAt;
        _wallet = wallet;
        _armory = armory;
        _roster = roster;
        _partyBook = partyBook;
        _questLog = questLog;
        _staminaBars = staminaBars;
        _giftBox = giftBox;
        _lotteryBook = lotteryBook;
        _exchangeLedger = exchangeLedger;
        _loginBonusCalendar = loginBonusCalendar;
        _memoryGemCase = memoryGemCase;
        _missionLog = missionLog;
    }

    public AccountNumber Number { get; }

    public long Version { get; private init; }

    public UserId UserId => UserId.For(Number);

    public PlayerProfile Profile { get; private set; }

    public IReadOnlyList<long> CompletedTutorialIds => _tutorialLog.CompletedIds;

    public IReadOnlyList<CharacterRecord> Characters => _roster.Characters;

    public IReadOnlyList<Party>? Parties => _partyBook.Parties;

    public int SelectedPartyId => _partyBook.SelectedPartyId;

    public IReadOnlyCollection<QuestChapterRecord> QuestChapters => _questLog.Chapters;

    public IReadOnlyCollection<LotteryRecord> Lotteries => _lotteryBook.Records;

    public int CharacterSeq => _roster.Sequence;

    public IReadOnlyList<EquipmentRecord> Equipments => _armory.Pieces;

    public int EquipmentSeq => _armory.Sequence;

    public Balances Items => _wallet.Items;

    public Balances Points => _wallet.Points;

    public IReadOnlyList<ManaBoard> ManaBoards => _roster.ManaBoards;

    public QuestBattle? QuestBattle => _questLog.Battle;

    public PaidQuestDrops? LastPaidQuestDrops => _questLog.LastPaidDrops;

    public int Gems => _wallet.Gems;

    public GameRegion Region { get; private set; }

    public UserRank Rank { get; private set; }

    public DateTimeOffset RegisteredAt { get; }

    public static Player Enroll(AccountNumber number, DateTimeOffset enrolledAt) =>
        new(
            number,
            PlayerProfile.Unnamed,
            TutorialLog.Empty,
            GameRegion.Americas,
            UserRank.Starting,
            enrolledAt,
            Wallet.Empty,
            Armory.Empty,
            Roster.Empty,
            PartyBook.Starter,
            QuestLog.Empty,
            StaminaBars.Full,
            GiftBox.Empty,
            LotteryBook.StartingAt(enrolledAt),
            ExchangeLedger.Empty,
            LoginBonusCalendar.Empty,
            MemoryGemCase.Empty,
            MissionLog.Empty);

    public static Player Reconstitute(
        AccountNumber number,
        PlayerProfile profile,
        TutorialLog tutorialLog,
        GameRegion region,
        UserRank rank,
        DateTimeOffset registeredAt,
        Wallet wallet,
        Armory armory,
        Roster roster,
        PartyBook partyBook,
        QuestLog questLog,
        StaminaBars staminaBars,
        GiftBox giftBox,
        LotteryBook lotteryBook,
        ExchangeLedger exchangeLedger,
        LoginBonusCalendar loginBonusCalendar,
        MemoryGemCase memoryGemCase,
        MissionLog missionLog,
        long version = 0,
        AbyssLog? abyssLog = null,
        EpisodeTicketBook? ticketBook = null,
        RankingLog? rankingLog = null)
    {
        lotteryBook.RestoreTutorial(tutorialLog.Has(TutorialLotteryStepId), registeredAt);

        return new(
            number, profile, tutorialLog, region, rank, registeredAt,
            wallet, armory, roster, partyBook, questLog, staminaBars, giftBox, lotteryBook, exchangeLedger, loginBonusCalendar,
            memoryGemCase, missionLog)
        {
            Version = version,
            _abyssLog = abyssLog ?? AbyssLog.Empty,
            _ticketBook = ticketBook ?? EpisodeTicketBook.Empty,
            _rankingLog = rankingLog ?? RankingLog.Empty,
        };
    }

    public IReadOnlyList<CharacterRecord> AllCharacters() => _roster.All(Profile.Gender, RegisteredAt);

    public CharacterRecord CharacterOf(string characterId) => _roster.Of(characterId, Profile.Gender, RegisteredAt);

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

    internal CharacterRecord GrantCharacter(long masterCharacterId, int rarity, long masterWeaponId, DateTimeOffset at) =>
        _roster.Add(masterCharacterId, rarity, masterWeaponId, at);

    public override bool Equals(object? obj) => obj is Player other && other.Number == Number;

    public override int GetHashCode() => Number.GetHashCode();
}
