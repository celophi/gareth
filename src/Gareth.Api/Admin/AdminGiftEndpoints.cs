using Gareth.Application.Gifts;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class AdminGiftEndpoints
{
    public static IEndpointRouteBuilder MapGiftAdminEndpoints(this IEndpointRouteBuilder admin)
    {
        admin.MapGet(AdminRoutes.Gifts, ListOptions).WithName("AdminGifts");
        admin.MapPost(AdminRoutes.Gifts, SendToEveryoneAsync).WithName("AdminSendGiftToEveryone");
        admin.MapPost(AdminRoutes.AccountGifts, SendAsync).WithName("AdminSendAccountGift");

        return admin;
    }

    private static IResult ListOptions(IOperatorGiftService operatorGiftService) =>
        TypedResults.Ok(operatorGiftService.ListChoices().ToOptions());

    private static async Task<IResult> SendToEveryoneAsync(GiftSending sending, IOperatorGiftService operatorGiftService)
    {
        var delivery = await operatorGiftService.SendToEveryoneAsync(sending.ToGift());

        return TypedResults.Ok(delivery.ToSummary());
    }

    private static async Task<IResult> SendAsync(long userId, GiftSending sending, IOperatorGiftService operatorGiftService)
    {
        var delivery = await operatorGiftService.SendAsync(userId, sending.ToGift());

        return TypedResults.Ok(delivery.ToSummary());
    }
}
