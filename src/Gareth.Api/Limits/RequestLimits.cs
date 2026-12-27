using System.Globalization;
using System.Threading.RateLimiting;
using Gareth.Api.Protocol;
using Gareth.Api.Proxies;
using Gareth.Api.Web;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Limits;

public static class RequestLimits
{
    public const string NewAccountsPolicy = "new-accounts";

    private static readonly TimeSpan NewAccountsWindow = TimeSpan.FromHours(1);
    private static readonly TimeSpan RequestsWindow = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddRequestLimits(this IServiceCollection services)
    {
        services.AddSingleton<AssetBudget>();
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<LimitsOptions>>((options, limits) =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                limits.Value.RequestsPerMinute > 0 && Covers(context.Request.Path)
                    ? RateLimitPartition.GetFixedWindowLimiter(ClientOf(context), _ => Window(limits.Value.RequestsPerMinute, RequestsWindow))
                    : RateLimitPartition.GetNoLimiter(string.Empty));

            options.AddPolicy(NewAccountsPolicy, context =>
                limits.Value.NewAccountsPerHour > 0
                    ? RateLimitPartition.GetFixedWindowLimiter(ClientOf(context), _ => Window(limits.Value.NewAccountsPerHour, NewAccountsWindow))
                    : RateLimitPartition.GetNoLimiter(string.Empty));

            options.OnRejected = (context, _) =>
            {
                var response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(RequestLimits))
                    .LogWarning("{Path} refused: {Client} is over a request limit", context.HttpContext.Request.Path, ClientOf(context.HttpContext));
                return ValueTask.CompletedTask;
            };
        });

        return services;
    }

    public static bool Covers(PathString path) =>
        GameRoutes.IsGame(path) || GameRoutes.IsGgl(path) || path.StartsWithSegments(WebEndpoints.Prefix);

    private static string ClientOf(HttpContext context) => ClientAddress.Of(context.Connection) ?? "unknown";

    private static FixedWindowRateLimiterOptions Window(int permits, TimeSpan window) => new()
    {
        PermitLimit = permits,
        Window = window,
        QueueLimit = 0,
    };
}
