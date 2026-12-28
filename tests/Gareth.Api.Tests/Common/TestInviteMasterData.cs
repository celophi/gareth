using System.Globalization;
using Gareth.Domain.Invites;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Common;

internal static class TestInviteMasterData
{
    public const long InviteId = 9001000001;
    public const long FirstChapterConditionId = 9001000101;
    public const long ThirdChapterConditionId = 9001000102;
    public const long RegisterConditionId = 9001000201;
    public const long FirstChapterId = 210010001109;
    public const long ThirdChapterId = 210010003112;
    public const long SenderRewardGroupId = 420062000001;
    public const long ReceiverRewardGroupId = 420062000002;
    public const int SenderGems = 500;
    public const int ReceiverGems = 1000;
    public const long ConditionClearedReasonId = 430000620000;
    public const long CodeEnteredReasonId = 430000620001;

    public static readonly DateTimeOffset ValidRegisteredAt = Defaults.RegisteredAt.AddDays(-1);

    public static string InviteCodeOf(long accountNumber) => InviteCodes.Of(AccountNumber.From(accountNumber));

    public static void SetUpInvites(this Mock<IMasterDataProvider> mock, ReleaseWindow? release = null)
    {
        mock.Setup(a => a.Invites).Returns(
        [
            new InviteMasterInfo(
                InviteId,
                1,
                2,
                ValidRegisteredAt,
                release ?? new ReleaseWindow(Defaults.UtcNow.UtcDateTime.AddDays(-30), Defaults.UtcNow.UtcDateTime.AddDays(30), false)),
        ]);
        mock.Setup(a => a.InviteConditionsOf(1)).Returns(
        [
            new InviteConditionMasterInfo(FirstChapterConditionId, 1, 1, FirstChapterId.ToString(CultureInfo.InvariantCulture), SenderRewardGroupId, 5, 1),
            new InviteConditionMasterInfo(ThirdChapterConditionId, 1, 1, ThirdChapterId.ToString(CultureInfo.InvariantCulture), SenderRewardGroupId, 5, 2),
        ]);
        mock.Setup(a => a.InviteConditionsOf(2)).Returns(
        [
            new InviteConditionMasterInfo(RegisterConditionId, 2, 0, string.Empty, ReceiverRewardGroupId, 1, 1),
        ]);
        mock.Setup(a => a.QuestRewardsOf(SenderRewardGroupId)).Returns(
            [new QuestRewardMasterInfo(420062000011, SenderRewardGroupId, RewardType.Gem, 0, SenderGems, IsGift: true)]);
        mock.Setup(a => a.QuestRewardsOf(ReceiverRewardGroupId)).Returns(
            [new QuestRewardMasterInfo(420062000021, ReceiverRewardGroupId, RewardType.Gem, 0, ReceiverGems, IsGift: true)]);
    }
}
