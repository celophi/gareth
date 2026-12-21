namespace Gareth.Domain.Providers;

public partial interface IMasterDataProvider
{
    IReadOnlyList<ManaBoardPanelMasterInfo> ManaBoardPanelsOf(long masterCharacterId);

    int ManaBoardItemGemPriceOf(long masterItemId);
}
