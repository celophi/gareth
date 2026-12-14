using System.Diagnostics.CodeAnalysis;
using Gareth.Domain.SharedKernel;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Gareth.Api.ErrorHandling;

[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "AddExceptionHandler in Program creates it.")]
internal sealed class GameExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<GameExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not GameException gameException)
        {
            return false;
        }

        logger.LogWarning("{Path} rejected: {ErrorType}", httpContext.Request.Path, gameException.ErrorType);

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Type = gameException.ErrorType.ToString(),
                Title = gameException.ErrorType.GetDescription(),
                Detail = gameException.Details,
                Status = StatusCodes.Status400BadRequest,
            },
        });
    }
}
