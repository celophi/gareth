namespace Gareth.Domain.Providers;

public partial interface IMasterDataProvider
{
    IReadOnlyList<LoginBonusContentMasterInfo> LoginBonusContentsOf(long masterLoginBonusId);

    IReadOnlyList<LoginBonusMasterInfo> LoginBonuses { get; }
}
