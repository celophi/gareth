using Gareth.Domain.SharedKernel;

namespace Gareth.Api.ErrorHandling;

public static class HttpStatusCodes
{
    public static int StatusOf(GameErrorType errorType) => errorType switch
    {
        GameErrorType.NoticeNotFound or GameErrorType.NoticeImageNotFound or GameErrorType.AssetNotFound => StatusCodes.Status404NotFound,
        _ => StatusCodes.Status400BadRequest,
    };
}
