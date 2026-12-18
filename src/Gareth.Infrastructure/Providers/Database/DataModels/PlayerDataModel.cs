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

    public List<QuestChapterDataModel> QuestChapters { get; init; } = [];

    public List<LotteryDataModel> Lotteries { get; init; } = [];

    public int CharacterSequence { get; init; } = StarterCharacterSequence;

    public List<EquipmentDataModel> Equipments { get; init; } = [];

    public int EquipmentSequence { get; init; }

    public List<BalanceDataModel> Items { get; init; } = [];

    public List<BalanceDataModel> Points { get; init; } = [];

    public List<ManaBoardDataModel> ManaBoards { get; init; } = [];

    public QuestBattleDataModel? QuestBattle { get; init; }

    public long RegisteredAt { get; init; }

    private const int PlayerDefaultPartyId = 1;

    private const int StarterCharacterSequence = 2;
}
