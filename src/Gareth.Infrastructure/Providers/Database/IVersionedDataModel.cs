namespace Gareth.Infrastructure.Providers.Database;

internal interface IVersionedDataModel
{
    long Version { get; }
}
