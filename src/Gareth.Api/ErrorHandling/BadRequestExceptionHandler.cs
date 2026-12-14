using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Gareth.Api.ErrorHandling;

[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "AddExceptionHandler in Program creates it.")]
internal sealed class BadRequestExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<BadRequestExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        logger.LogWarning("{Path} could not be read: {Message}", httpContext.Request.Path, badRequest.Message);

        httpContext.Response.StatusCode = badRequest.StatusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Title = "The request body could not be read.",
                Status = badRequest.StatusCode,
            },
        });
    }
}
