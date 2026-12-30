using Gareth.Domain.Abysses;
using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Exchanges;
using Gareth.Domain.Friends;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.Invites;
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

    private readonly PlayerParts _parts;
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
    private readonly AbyssLog _abyssLog;
    private readonly EpisodeTicketBook _ticketBook;
    private readonly RankingLog _rankingLog;
    private readonly LinkLevelBook _linkLevelBook;
    private readonly WeaponLevelBook _weaponLevelBook;
    private readonly HelperLog _helperLog;
    private readonly Invitation _invitation;
    private readonly List<MissionCount> _missionCounts = [];
    private bool _missionsDue;
    private int? _friendCount;

    private Player(PlayerParts parts)
    {
        _parts = parts;
        Number = parts.Number;
        Version = parts.Version;
        RegisteredAt = parts.RegisteredAt;
        Profile = parts.Profile;
        Region = parts.Region;
        Rank = parts.Rank;
        _tutorialLog = parts.TutorialLog;
        _wallet = parts.Wallet;
        _armory = parts.Armory;
        _roster = parts.Roster;
        _partyBook = parts.PartyBook;
        _questLog = parts.QuestLog;
        _staminaBars = parts.StaminaBars;
        _giftBox = parts.GiftBox;
        LaunchBonusesIssued = parts.LaunchBonusesIssued;
        _lotteryBook = parts.LotteryBook;
        _lotteryBook.RestoreTutorial(_tutorialLog.Has(TutorialLotteryStepId), RegisteredAt);
        _exchangeLedger = parts.ExchangeLedger;
        _loginBonusCalendar = parts.LoginBonusCalendar;
        _memoryGemCase = parts.MemoryGemCase;
        _missionLog = parts.MissionLog;
        _abyssLog = parts.AbyssLog;
        _ticketBook = parts.TicketBook;
        _rankingLog = parts.RankingLog;
        _linkLevelBook = parts.LinkLevelBook;
        _weaponLevelBook = parts.WeaponLevelBook;
        _helperLog = parts.HelperLog;
        _invitation = parts.Invitation;
    }

    public AccountNumber Number { get; }

    public long Version { get; }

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

    public IReadOnlyList<GemSpend> GemSpends => _wallet.GemSpends;

    public GameRegion Region { get; private set; }

    public UserRank Rank { get; private set; }

    public DateTimeOffset RegisteredAt { get; }

    public static Player Enroll(AccountNumber number, DateTimeOffset enrolledAt) =>
        new(new PlayerParts
        {
            Number = number,
            Version = 0,
            RegisteredAt = enrolledAt,
            Profile = PlayerProfile.Unnamed,
            Region = GameRegion.Americas,
            Rank = UserRank.Starting,
            TutorialLog = TutorialLog.Empty,
            Wallet = Wallet.Empty,
            Armory = Armory.Empty,
            Roster = Roster.Empty,
            PartyBook = PartyBook.Starter,
            QuestLog = QuestLog.Empty,
            StaminaBars = StaminaBars.Full,
            GiftBox = GiftBox.Empty,
            LotteryBook = LotteryBook.StartingAt(enrolledAt),
            ExchangeLedger = ExchangeLedger.Empty,
            LoginBonusCalendar = LoginBonusCalendar.Empty,
            MemoryGemCase = MemoryGemCase.Empty,
            MissionLog = MissionLog.Empty,
            AbyssLog = AbyssLog.Empty,
            TicketBook = EpisodeTicketBook.Empty,
            RankingLog = RankingLog.Empty,
            LinkLevelBook = LinkLevelBook.Empty,
            WeaponLevelBook = WeaponLevelBook.Empty,
            HelperLog = HelperLog.Empty,
            Invitation = Invitation.Empty,
        });

    public static Player Reconstitute(PlayerParts parts) => new(parts);

    public IReadOnlyList<CharacterRecord> AllCharacters() => _roster.All(Profile.Gender, RegisteredAt);

    public CharacterRecord CharacterOf(string characterId) => _roster.Of(characterId, Profile.Gender, RegisteredAt);

    public CharacterView ViewOf(CharacterRecord character) =>
        new(character, EquipmentIdsOf(character.CharacterId), MemoryGemIdOf(character.CharacterId));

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
