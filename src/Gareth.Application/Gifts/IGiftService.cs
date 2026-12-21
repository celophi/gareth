using Gareth.Domain.Gifts;
using Gareth.Domain.Players;

namespace Gareth.Application.Gifts;

public interface IGiftService
{
    Task<GiftReceipt> ReceiveAsync(UserId userId, IReadOnlyList<string> giftIds);

    Task<Player> ExtendAsync(UserId userId, int extendsType);
}
