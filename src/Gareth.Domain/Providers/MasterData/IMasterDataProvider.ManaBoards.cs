namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    IReadOnlyList<ManaBoardPanelMasterInfo> ManaBoardPanelsOf(long masterCharacterId);

    int ManaBoardItemGemPriceOf(long masterItemId);
}
