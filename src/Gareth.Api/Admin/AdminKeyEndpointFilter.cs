using System.Security.Cryptography;
using System.Text;
using Gareth.Shared;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Admin;

public sealed class AdminKeyEndpointFilter(IOptions<AdminOptions> options) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var expected = options.Value.ApiKey;
        var supplied = context.HttpContext.Request.Headers[AdminHeaders.ApiKey].FirstOrDefault();

        if (string.IsNullOrEmpty(expected) || supplied is null || !Matches(expected, supplied))
        {
            return TypedResults.Unauthorized();
        }

        return await next(context);
    }

    private static bool Matches(string expected, string supplied) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
            SHA256.HashData(Encoding.UTF8.GetBytes(supplied)));
}
