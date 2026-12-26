using Gareth.Domain.Invites;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class InvitationMapping
{
    public static PlayerDataModel WithInvitation(this PlayerDataModel data, Player player) => data with
    {
        InvitedBy = player.InvitedBy?.Value ?? 0,
        InviteRewards = [.. player.InviteRewardsIssued.Select(count => new InviteRewardDataModel
        {
            MasterInviteConditionId = count.MasterInviteConditionId,
            Count = count.Count,
        })],
    };

    public static Invitation InvitationOf(PlayerDataModel data) => new(
        data.InvitedBy > 0 ? AccountNumber.From(data.InvitedBy) : null,
        data.InviteRewards.Select(count => new InviteRewardCount(count.MasterInviteConditionId, count.Count)));

    public static Invitee InviteeOf(PlayerDataModel data) => new(
        AccountNumber.From(data.Number),
        data.QuestChapters.Where(chapter => chapter.ClearCount > 0).Select(chapter => chapter.MasterQuestChapterId).ToHashSet());
}
