namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    long DefineValueOf(string defineName);
}
