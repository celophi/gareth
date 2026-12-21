namespace Gareth.Domain.Providers;

public partial interface IMasterDataProvider
{
    long DefineValueOf(string defineName);
}
