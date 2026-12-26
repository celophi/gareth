using Gareth.Domain.Characters;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record PlayerDataModel
{
    public long Number { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Comment { get; init; } = string.Empty;

    public int Gender { get; init; }

    public long FavoriteMasterCharacterId { get; init; }

    public List<long> CompletedTutorialIds { get; init; } = [];

    public List<CharacterDataModel> Characters { get; init; } = [];

    public List<PartyDataModel>? Parties { get; init; }

    public int SelectedPartyId { get; init; } = PlayerDefaultPartyId;

    public List<MultiPartyDataModel>? MultiParties { get; init; }

    public int SelectedMultiPartyId { get; init; } = PlayerDefaultPartyId;

    public List<SupportPartySlotDataModel>? SupportSlots { get; init; }

    public List<QuestChapterDataModel> QuestChapters { get; init; } = [];

    public List<LotteryDataModel> Lotteries { get; init; } = [];

    public int CharacterSequence { get; init; } = StarterCharacterSequence;

    public List<EquipmentDataModel> Equipments { get; init; } = [];

    public int EquipmentSequence { get; init; }

    public List<MemoryGemDataModel> MemoryGems { get; init; } = [];

    public int MemoryGemSequence { get; init; }

    public List<BalanceDataModel> Items { get; init; } = [];

    public List<BalanceDataModel> Points { get; init; } = [];

    public List<ManaBoardDataModel> ManaBoards { get; init; } = [];

    public QuestBattleDataModel? QuestBattle { get; init; }

    public PaidQuestDropsDataModel? LastPaidQuestDrops { get; init; }

    public List<LoginBonusDataModel> LoginBonuses { get; init; } = [];

    public int Gems { get; init; }

    public List<GemSpendDataModel> GemSpends { get; init; } = [];

    public List<ExchangeDataModel> Exchanges { get; init; } = [];

    public string? Region { get; init; }

    public int ExtendCharacterCount { get; init; }

    public int ExtendMemoryGemCount { get; init; }

    public int ExtendEquipmentCount { get; init; }

    public List<GiftDataModel> Gifts { get; init; } = [];

    public int GiftSequence { get; init; }

    public List<CharacterDataModel> StarterCharacters { get; init; } = [];

    public long CompanionMasterCharacterId { get; init; } = StarterRoster.HawkeyeMasterCharacterId;

    public long RankExp { get; init; }

    public int RankLevel { get; init; }

    public List<WeaponDataModel> Weapons { get; init; } = [];

    public StaminaDataModel? Stamina { get; init; }

    public StaminaDataModel? EventStamina { get; init; }

    public long RegisteredAt { get; init; }

    public List<MissionDataModel> Missions { get; init; } = [];

    public List<BingoSheetDataModel> BingoSheets { get; init; } = [];

    public long? MissionsSeenAt { get; init; }

    public List<long> TitleIds { get; init; } = [];

    public List<long> StampGroupIds { get; init; } = [];

    public List<AbyssDataModel> Abysses { get; init; } = [];

    public List<EpisodeTicketDataModel> EpisodeTickets { get; init; } = [];

    public List<RankingDataModel> Rankings { get; init; } = [];

    public List<RankingPartyDataModel> RankingParties { get; init; } = [];

    public List<LinkLevelDataModel> LinkLevels { get; init; } = [];

    public List<WeaponLevelDataModel> WeaponLevels { get; init; } = [];

    public List<HelperUseDataModel> HelperUses { get; init; } = [];

    public long InvitedBy { get; init; }

    public List<InviteRewardDataModel> InviteRewards { get; init; } = [];

    public long Version { get; init; }

    private const int PlayerDefaultPartyId = 1;

    private const int StarterCharacterSequence = 2;
}
