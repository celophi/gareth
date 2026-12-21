namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record EpisodeTicketDataModel
{
    public long MasterQuestEpisodeId { get; init; }

    public int ConsumedCount { get; init; }

    public long? LastConsumedAt { get; init; }
}
