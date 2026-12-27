using Gareth.Domain.Gifts;
using Gareth.Domain.Players;

namespace Gareth.Application.Home;

public sealed record HomeOverview(UserStatus Status, IReadOnlyList<GiftRecord> Gifts, int ReceivedFriendApplications);
