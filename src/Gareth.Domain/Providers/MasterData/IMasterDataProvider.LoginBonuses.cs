namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    IReadOnlyList<LoginBonusContentMasterInfo> LoginBonusContentsOf(long masterLoginBonusId);

    IReadOnlyList<LoginBonusMasterInfo> LoginBonuses { get; }
}
