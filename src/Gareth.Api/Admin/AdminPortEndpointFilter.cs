using Microsoft.Extensions.Options;

namespace Gareth.Api.Admin;

public sealed class AdminPortEndpointFilter(IOptions<AdminOptions> options) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        options.Value.Port is { } port && context.HttpContext.Connection.LocalPort != port
            ? TypedResults.NotFound()
            : await next(context);
}
