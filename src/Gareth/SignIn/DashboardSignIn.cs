using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Gareth.SignIn;

public static class DashboardSignIn
{
    public const string SignInPath = "/sign-in";
    public const string SignOutPath = "/sign-out";

    private const string AttemptsPolicy = "sign-in-attempts";
    private const string Operator = "operator";
    private const int AttemptsPerWindow = 10;
    private static readonly TimeSpan AttemptsWindow = TimeSpan.FromMinutes(15);

    public static IServiceCollection AddDashboardSignIn(this IServiceCollection services)
    {
        services.AddOptions<DashboardOptions>().BindConfiguration(DashboardOptions.Section);
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = SignInPath;
                options.Cookie.Name = "gareth-dashboard";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = TimeSpan.FromHours(12);
                options.SlidingExpiration = true;
            });
        services.AddAuthorization();
        services.AddCascadingAuthenticationState();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, cancellationToken) =>
                new ValueTask(context.HttpContext.Response.WriteAsync("Too many sign-in tries. Wait a few minutes and try again.", cancellationToken));
            options.AddPolicy(AttemptsPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = AttemptsPerWindow, Window = AttemptsWindow, QueueLimit = 0 }));
        });

        return services;
    }

    public static bool RequiresSignIn(this WebApplication app) =>
        app.Services.GetRequiredService<IOptions<DashboardOptions>>().Value.RequiresSignIn;

    public static void MapDashboardSignIn(this WebApplication app)
    {
        app.MapPost(SignInPath, SignInAsync).RequireRateLimiting(AttemptsPolicy);
        app.MapPost(SignOutPath, async (HttpContext context) =>
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.LocalRedirect(SignInPath);
        });
    }

    private static async Task<IResult> SignInAsync(
        HttpContext context, [FromForm] string? password, [FromForm] string? returnUrl, IOptions<DashboardOptions> options)
    {
        if (!Matches(password ?? string.Empty, options.Value.Password))
        {
            return Results.LocalRedirect($"{SignInPath}?failed=true");
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, Operator)], CookieAuthenticationDefaults.AuthenticationScheme);
        await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        return Results.LocalRedirect(IsLocal(returnUrl) ? returnUrl! : "/");
    }

    private static bool Matches(string sent, string expected) =>
        CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(sent)), SHA256.HashData(Encoding.UTF8.GetBytes(expected)));

    private static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url) && url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal) && !url.StartsWith("/\\", StringComparison.Ordinal);
}
