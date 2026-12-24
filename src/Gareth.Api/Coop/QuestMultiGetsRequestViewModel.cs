namespace Gareth.Api.Coop;

public sealed record QuestMultiGetsRequestViewModel(long MasterQuestChapterId)
{
    public long? ChapterOrAny() => MasterQuestChapterId > 0 ? MasterQuestChapterId : null;
}
