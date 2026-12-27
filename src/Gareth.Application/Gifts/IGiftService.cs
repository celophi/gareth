using Gareth.Domain.Gifts;
using Gareth.Domain.Players;

namespace Gareth.Application.Gifts;

public interface IGiftService
{
    Task<IReadOnlyList<GiftRecord>> ListAsync(UserId userId);

    Task<GiftReceipt> ReceiveAsync(UserId userId, IReadOnlyList<string> giftIds);

    Task<(UserStatus UserStatus, int Gems)> ExtendAsync(UserId userId, int extendsType);
}
