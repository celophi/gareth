namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record LinkLevelDataModel
{
    public long MasterIdentityId { get; init; }

    public int Exp { get; init; }

    public int Level { get; init; }

    public int ReceivedLevel { get; init; }

    public bool IsConfirmed { get; init; }
}
