namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record PaidQuestDropsDataModel
{
    public long MasterQuestChapterId { get; init; }

    public List<long> MasterQuestDropIds { get; init; } = [];
}
