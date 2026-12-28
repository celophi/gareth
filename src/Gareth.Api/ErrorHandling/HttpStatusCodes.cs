using Gareth.Domain.SharedKernel;

namespace Gareth.Api.ErrorHandling;

public static class HttpStatusCodes
{
    public static int StatusOf(GameErrorType errorType) => errorType switch
    {
        GameErrorType.NoticeNotFound or GameErrorType.NoticeImageNotFound or GameErrorType.AssetNotFound
            or GameErrorType.PlayerNotFound or GameErrorType.TraderPointItemNotFound
            or GameErrorType.EventPointNotFound or GameErrorType.InventoryItemNotFound
            => StatusCodes.Status404NotFound,
        GameErrorType.AccountBalanceChanged or GameErrorType.AccountTransferChanged => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest,
    };
}
