using Gareth.Domain.Characters;
using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record PlayerDataModel : IVersionedDataModel
{
    [BsonId]
    public long Number { get; init; }

    [BsonElement("name")]
    public string Name { get; init; } = string.Empty;

    [BsonElement("comment")]
    public string Comment { get; init; } = string.Empty;

    [BsonElement("gender")]
    public int Gender { get; init; }

    [BsonElement("favoriteMasterCharacterId")]
    public long FavoriteMasterCharacterId { get; init; }

    [BsonElement("completedTutorialIds")]
    public List<long> CompletedTutorialIds { get; init; } = [];

    [BsonElement("characters")]
    public List<CharacterDataModel> Characters { get; init; } = [];

    [BsonElement("parties")]
    public List<PartyDataModel>? Parties { get; init; }

    [BsonElement("selectedPartyId")]
    public int SelectedPartyId { get; init; } = PlayerDefaultPartyId;

    [BsonElement("multiParties")]
    public List<MultiPartyDataModel>? MultiParties { get; init; }

    [BsonElement("selectedMultiPartyId")]
    public int SelectedMultiPartyId { get; init; } = PlayerDefaultPartyId;

    [BsonElement("supportSlots")]
    public List<SupportPartySlotDataModel>? SupportSlots { get; init; }

    [BsonElement("questChapters")]
    public List<QuestChapterDataModel> QuestChapters { get; init; } = [];

    [BsonElement("lotteries")]
    public List<LotteryDataModel> Lotteries { get; init; } = [];

    [BsonElement("characterSequence")]
    public int CharacterSequence { get; init; } = StarterCharacterSequence;

    [BsonElement("equipments")]
    public List<EquipmentDataModel> Equipments { get; init; } = [];

    [BsonElement("equipmentSequence")]
    public int EquipmentSequence { get; init; }

    [BsonElement("memoryGems")]
    public List<MemoryGemDataModel> MemoryGems { get; init; } = [];

    [BsonElement("memoryGemSequence")]
    public int MemoryGemSequence { get; init; }

    [BsonElement("items")]
    public List<BalanceDataModel> Items { get; init; } = [];

    [BsonElement("points")]
    public List<BalanceDataModel> Points { get; init; } = [];

    [BsonElement("manaBoards")]
    public List<ManaBoardDataModel> ManaBoards { get; init; } = [];

    [BsonElement("questBattle")]
    public QuestBattleDataModel? QuestBattle { get; init; }

    [BsonElement("lastPaidQuestDrops")]
    public PaidQuestDropsDataModel? LastPaidQuestDrops { get; init; }

    [BsonElement("loginBonuses")]
    public List<LoginBonusDataModel> LoginBonuses { get; init; } = [];

    [BsonElement("gems")]
    public int Gems { get; init; }

    [BsonElement("gemSpends")]
    public List<GemSpendDataModel> GemSpends { get; init; } = [];

    [BsonElement("exchanges")]
    public List<ExchangeDataModel> Exchanges { get; init; } = [];

    [BsonElement("region")]
    public string? Region { get; init; }

    [BsonElement("extendCharacterCount")]
    public int ExtendCharacterCount { get; init; }

    [BsonElement("extendMemoryGemCount")]
    public int ExtendMemoryGemCount { get; init; }

    [BsonElement("extendEquipmentCount")]
    public int ExtendEquipmentCount { get; init; }

    [BsonElement("gifts")]
    public List<GiftDataModel> Gifts { get; init; } = [];

    [BsonElement("giftSequence")]
    public int GiftSequence { get; init; }

    [BsonElement("launchBonusesIssued")]
    public bool LaunchBonusesIssued { get; init; }

    [BsonElement("starterCharacters")]
    public List<CharacterDataModel> StarterCharacters { get; init; } = [];

    [BsonElement("companionMasterCharacterId")]
    public long CompanionMasterCharacterId { get; init; } = StarterRoster.HawkeyeMasterCharacterId;

    [BsonElement("rankExp")]
    public long RankExp { get; init; }

    [BsonElement("rankLevel")]
    public int RankLevel { get; init; }

    [BsonElement("weapons")]
    public List<WeaponDataModel> Weapons { get; init; } = [];

    [BsonElement("stamina")]
    public StaminaDataModel? Stamina { get; init; }

    [BsonElement("eventStamina")]
    public StaminaDataModel? EventStamina { get; init; }

    [BsonElement("registeredAt")]
    public long RegisteredAt { get; init; }

    [BsonElement("missions")]
    public List<MissionDataModel> Missions { get; init; } = [];

    [BsonElement("bingoSheets")]
    public List<BingoSheetDataModel> BingoSheets { get; init; } = [];

    [BsonElement("missionsSeenAt")]
    public long? MissionsSeenAt { get; init; }

    [BsonElement("titleIds")]
    public List<long> TitleIds { get; init; } = [];

    [BsonElement("stampGroupIds")]
    public List<long> StampGroupIds { get; init; } = [];

    [BsonElement("abysses")]
    public List<AbyssDataModel> Abysses { get; init; } = [];

    [BsonElement("episodeTickets")]
    public List<EpisodeTicketDataModel> EpisodeTickets { get; init; } = [];

    [BsonElement("rankings")]
    public List<RankingDataModel> Rankings { get; init; } = [];

    [BsonElement("rankingParties")]
    public List<RankingPartyDataModel> RankingParties { get; init; } = [];

    [BsonElement("linkLevels")]
    public List<LinkLevelDataModel> LinkLevels { get; init; } = [];

    [BsonElement("weaponLevels")]
    public List<WeaponLevelDataModel> WeaponLevels { get; init; } = [];

    [BsonElement("helperUses")]
    public List<HelperUseDataModel> HelperUses { get; init; } = [];

    [BsonElement("invitedBy")]
    public long InvitedBy { get; init; }

    [BsonElement("inviteRewards")]
    public List<InviteRewardDataModel> InviteRewards { get; init; } = [];

    [BsonElement("version")]
    public long Version { get; init; }

    private const int PlayerDefaultPartyId = 1;

    private const int StarterCharacterSequence = 2;
}
