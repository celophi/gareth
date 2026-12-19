using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol;

public sealed class PathNormalizationMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        context.Features.Set(new PathAsSent(path));

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments is [var first, _, ..] && GameRegion.FromCode(first) is { } region)
        {
            context.Features.Set(new RequestRegion(region));
            context.Request.Path = "/" + string.Join('/', segments[1..]);
        }
        else if (path.Contains("//", StringComparison.Ordinal))
        {
            context.Request.Path = "/" + string.Join('/', segments);
        }

        return next(context);
    }
}
