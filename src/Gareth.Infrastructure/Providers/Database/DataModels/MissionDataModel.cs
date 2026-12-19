namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record MissionDataModel
{
    public long MasterMissionId { get; init; }

    public long Count { get; init; }

    public int Status { get; init; }
}
