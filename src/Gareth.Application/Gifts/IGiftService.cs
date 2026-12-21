using Gareth.Domain.Gifts;
using Gareth.Domain.Players;

namespace Gareth.Application.Gifts;

public interface IGiftService
{
    Task<GiftReceipt> ReceiveAsync(string? userId, IReadOnlyList<string> giftIds);

    Task<Player> ExtendAsync(string? userId, int extendsType);
}
