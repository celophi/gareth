
namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal record QuestChapterDataModel
{
    public long MasterQuestChapterId { get; init; }

    public int PlayCount { get; init; }

    public int ClearCount { get; init; }

    public int ClearTime { get; init; }
}
