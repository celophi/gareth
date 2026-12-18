using System.Reflection;
using Gareth.Api.Maintenance;
using Gareth.Api.Protocol;
using Gareth.Application.Identity;
using Gareth.Application.Operations;
using Gareth.Domain.Identity;
using Gareth.Infrastructure.Providers.Signing;
using Gareth.Shared;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Admin;

public static class AdminEndpoints
{
    public const int DefaultRequestCount = 100;

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/admin").WithTags("Admin").AddEndpointFilter<AdminKeyEndpointFilter>();

        admin.MapGet("/status", GetStatusAsync).WithName("AdminStatus");
        admin.MapGet("/accounts", ListAccountsAsync).WithName("AdminAccounts");
        admin.MapGet("/requests", ListRequestsAsync).WithName("AdminRequests");
        admin.MapPost("/imports", ImportAccountAsync).WithName("AdminImportAccount");

        return app;
    }

    private static async Task<IResult> GetStatusAsync(
        IAccountOverviewService accountOverviewService,
        IResponseSigningProvider signingProvider,
        IOptions<GameProtocolOptions> gameOptions,
        IOptions<MaintenanceOptions> maintenanceOptions) =>
        TypedResults.Ok(new ServerStatus(
            typeof(AdminEndpoints).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown",
            await accountOverviewService.CountAsync(),
            signingProvider.PublicKeyFingerprint,
            gameOptions.Value.ServerHash,
            string.IsNullOrEmpty(gameOptions.Value.CatalogHash) ? null : gameOptions.Value.CatalogHash,
            maintenanceOptions.Value.Enabled > 0));

    private static async Task<IResult> ListAccountsAsync(IAccountOverviewService accountOverviewService) =>
        TypedResults.Ok((await accountOverviewService.ListAsync())
            .Select(overview => new AccountSummary(
                overview.Player?.UserId.Value,
                overview.Account.XUid.ToString(),
                overview.Account.Uuid.Value,
                overview.Player?.Profile.Name,
                overview.Account.RegisteredAt))
            .ToList());

    private static async Task<IResult> ListRequestsAsync(IRequestLogService requestLogService, int? count) =>
        TypedResults.Ok((await requestLogService.ListRecentAsync(count ?? DefaultRequestCount))
            .Select(record => new RequestLogEntry(
                record.At,
                record.Method,
                record.Path,
                record.StatusCode,
                Math.Round(record.Duration.TotalMilliseconds, 1),
                record.PlayerId,
                record.Body))
            .ToList());

    private static async Task<IResult> ImportAccountAsync(
        ImportAccountRequestViewModel request,
        IIdentityService identityService)
    {
        var account = await identityService.ImportAsync(
            request.Uuid,
            request.AccountNumber,
            request.DeviceId,
            request.DevicePublicKey);

        return TypedResults.Ok(new ImportedAccountSummary(account.XUid.ToString(), account.Uuid.Value));
    }
}
