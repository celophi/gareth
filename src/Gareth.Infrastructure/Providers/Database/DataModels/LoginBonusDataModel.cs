namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record LoginBonusDataModel
{
    public long MasterLoginBonusId { get; init; }

    public int LastReceivedLap { get; init; }

    public int LastReceivedDay { get; init; }

    public long LastReceivedAt { get; init; }
}
