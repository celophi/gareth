namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    IReadOnlyList<ObtainableMasterInfo> ObtainableCharacters { get; }

    IReadOnlyList<ObtainableMasterInfo> ObtainableMemoryGems { get; }
}
