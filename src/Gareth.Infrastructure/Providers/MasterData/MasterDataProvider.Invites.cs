using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, InviteRow> invites = Load("MasterInvite.json", ReadInvites, options.Directory);
    private readonly Dictionary<long, List<InviteConditionMasterInfo>> inviteConditions =
        Load("MasterInviteCondition.json", ReadInviteConditions, options.Directory);

    public IReadOnlyList<InviteMasterInfo> Invites =>
        [
            .. invites.Values.Select(row => new InviteMasterInfo(
                row.MasterInviteId,
                row.SenderInviteConditionGroupId,
                row.ReceiverInviteConditionGroupId,
                TimeOf(row.ValidRegisteredAt, calendar) is { } time ? new DateTimeOffset(time, TimeSpan.Zero) : null,
                ReleaseOf(row.ReleaseLabel))),
        ];

    public IReadOnlyList<InviteConditionMasterInfo> InviteConditionsOf(long groupId) =>
        inviteConditions.TryGetValue(groupId, out var rows) ? rows : [];

    private static Dictionary<long, InviteRow> ReadInvites(Stream stream) =>
        JsonSerializer.Deserialize<List<InviteRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterInviteId);

    private static Dictionary<long, List<InviteConditionMasterInfo>> ReadInviteConditions(Stream stream) =>
        JsonSerializer.Deserialize<List<InviteConditionRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterInviteConditionGroupId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderBy(row => row.SortOrder)
                    .Select(row => new InviteConditionMasterInfo(
                        row.MasterInviteConditionId,
                        row.MasterInviteConditionGroupId,
                        row.InviteConditionType,
                        row.ConditionValue1 ?? string.Empty,
                        row.MasterRewardGroupId,
                        row.RewardIssueCount,
                        row.SortOrder))
                    .ToList());

    private sealed record InviteRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterInviteId { get; init; }

        public long SenderInviteConditionGroupId { get; init; }

        public long ReceiverInviteConditionGroupId { get; init; }

        public string? ValidRegisteredAt { get; init; }
    }

    private sealed record InviteConditionRow
    {
        public long MasterInviteConditionId { get; init; }

        public long MasterInviteConditionGroupId { get; init; }

        public int InviteConditionType { get; init; }

        public string? ConditionValue1 { get; init; }

        public long MasterRewardGroupId { get; init; }

        public int RewardIssueCount { get; init; }

        public int SortOrder { get; init; }
    }
}
