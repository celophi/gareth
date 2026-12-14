using Gareth.Api.Protocol;

namespace Gareth.Api.ErrorHandling;

internal sealed class GameBodyNotFoundResult : IResult
{
    public static GameBodyNotFoundResult Instance { get; } = new();

    public Task ExecuteAsync(HttpContext httpContext)
    {
        if (httpContext.Request.Path.StartsWithSegments("/api") ||
            httpContext.Request.Path.StartsWithSegments("/v1.0"))
        {
            return new GameResult(new { code = 1 }).ExecuteAsync(httpContext);
        }

        httpContext.Response.StatusCode = StatusCodes.Status404NotFound;

        return Task.CompletedTask;
    }
}
