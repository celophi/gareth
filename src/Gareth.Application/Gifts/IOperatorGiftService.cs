using Gareth.Domain.Gifts;

namespace Gareth.Application.Gifts;

public interface IOperatorGiftService
{
    IReadOnlyList<GiftChoice> ListChoices();

    Task<OperatorGiftDelivery> SendAsync(long userId, OperatorGift gift);

    Task<OperatorGiftDelivery> SendToEveryoneAsync(OperatorGift gift);
}
