using Gareth.Domain.Gifts;
using Gareth.Domain.Invites;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public string InviteCode => InviteCodes.Of(Number);

    public AccountNumber? InvitedBy => _invitation.InvitedBy;

    public IReadOnlyList<InviteRewardCount> InviteRewardsIssued => _invitation.Issued;

    public InviteSummary ViewInvite(
        long masterInviteId, IReadOnlyList<Invitee> invitees, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var invite = masterDataProvider.Invites.FirstOrDefault(invite => invite.MasterInviteId == masterInviteId && invite.Release.IsOpenAt(now, Region))
            ?? throw new GameException(GameErrorType.InviteClosed, $"Invite campaign {masterInviteId} is not open.");
        var conditions = masterDataProvider.InviteConditionsOf(invite.SenderConditionGroupId);
        List<(QuestRewardMasterInfo, long)> rewards = [];
        foreach (var condition in conditions)
        {
            var reached = Math.Min(condition.RewardIssueCount, invitees.Count(condition.IsMetBy));
            var issued = _invitation.IssuedOf(condition.MasterInviteConditionId);
            if (reached <= issued)
            {
                continue;
            }

            _invitation.Issue(condition.MasterInviteConditionId, reached);
            rewards.AddRange(Enumerable.Range(0, reached - issued)
                .SelectMany(_ => masterDataProvider.QuestRewardsOf(condition.MasterRewardGroupId))
                .Select(reward => (reward, GiftReasons.InviteConditionCleared)));
        }

        return new InviteSummary(
            InviteCode,
            [.. conditions.Select(condition => new InviteRewardCount(
                condition.MasterInviteConditionId, _invitation.IssuedOf(condition.MasterInviteConditionId)))],
            GrantOrSend(rewards, masterDataProvider, now));
    }

    public GrantedRewards EnterInviteCode(AccountNumber inviter, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var invite = masterDataProvider.Invites.FirstOrDefault(invite => invite.Release.IsOpenAt(now, Region))
            ?? throw new GameException(GameErrorType.InviteClosed, "No invite campaign is open.");
        if (invite.ValidRegisteredAt is { } since && RegisteredAt <= since)
        {
            throw new GameException(
                GameErrorType.InviteClosed, $"Player {Number.Value} started before invite campaign {invite.MasterInviteId} began.");
        }

        if (inviter == Number)
        {
            throw new GameException(GameErrorType.InviteOwnCode, $"Player {Number.Value} entered their own invite code.");
        }

        if (_invitation.InvitedBy is { } invitedBy)
        {
            throw new GameException(
                GameErrorType.InviteAlreadyEntered, $"Player {Number.Value} already entered the invite code of player {invitedBy.Value}.");
        }

        _invitation.Register(inviter);
        List<(QuestRewardMasterInfo, long)> rewards =
        [
            .. masterDataProvider.InviteConditionsOf(invite.ReceiverConditionGroupId)
                .Where(condition => condition.ConditionType == InviteConditionMasterInfo.RegisterConditionType)
                .SelectMany(condition => Enumerable.Range(0, condition.RewardIssueCount)
                    .SelectMany(_ => masterDataProvider.QuestRewardsOf(condition.MasterRewardGroupId)))
                .Select(reward => (reward, GiftReasons.InviteCodeEntered)),
        ];

        return GrantOrSend(rewards, masterDataProvider, now);
    }
}
