namespace Gareth.Domain.Providers;

public partial interface IMasterDataProvider
{
    IReadOnlyList<int> UserLevelExp { get; }

    int MaxStaminaOf(int rankLevel, bool isEvent);

    StaminaItemMasterInfo? FindStaminaItem(long masterItemId);

    int StaminaGemPriceOf(int staminaType, int sortOrder);
}
