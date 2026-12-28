using Gareth.Domain.Invites;

namespace Gareth.Domain.Providers.MasterData;

public sealed record InviteConditionMasterInfo(
    long MasterInviteConditionId,
    long GroupId,
    int ConditionType,
    string ConditionValue1,
    long MasterRewardGroupId,
    int RewardIssueCount,
    int SortOrder)
{
    public const int RegisterConditionType = 0;

    public const int ChapterClearConditionType = 1;

    public long ConditionChapterId => long.TryParse(ConditionValue1, out var chapterId) ? chapterId : 0;

    public bool IsMetBy(Invitee invitee) =>
        ConditionType == ChapterClearConditionType && invitee.ClearedChapterIds.Contains(ConditionChapterId);
}
