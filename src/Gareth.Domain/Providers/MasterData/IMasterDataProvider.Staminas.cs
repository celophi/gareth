namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    IReadOnlyList<int> UserLevelExp { get; }

    int MaxStaminaOf(int rankLevel, bool isEvent);

    int MaxFriendCountOf(int rankLevel);

    StaminaItemMasterInfo? FindStaminaItem(long masterItemId);

    int StaminaGemPriceOf(int staminaType, int sortOrder);
}
