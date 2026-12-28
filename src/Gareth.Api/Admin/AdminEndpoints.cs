using System.Reflection;
using Gareth.Api.Maintenance;
using Gareth.Api.Protocol;
using Gareth.Application.Calendars;
using Gareth.Application.Identity;
using Gareth.Application.Operations;
using Gareth.Shared;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Admin;

public static class AdminEndpoints
{
    public const int DefaultRequestCount = 100;

    private static readonly string Version =
        typeof(AdminEndpoints).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/").WithTags("Admin")
            .AddEndpointFilter<AdminPortEndpointFilter>()
            .AddEndpointFilter<AdminKeyEndpointFilter>();

        admin.MapGet(AdminRoutes.Status, GetStatusAsync).WithName("AdminStatus");
        admin.MapGet(AdminRoutes.Accounts, ListAccountsAsync).WithName("AdminAccounts");
        admin.MapGet(AdminRoutes.Requests, ListRequestsAsync).WithName("AdminRequests");
        admin.MapPost(AdminRoutes.Imports, ImportAccountAsync).WithName("AdminImportAccount");
        admin.MapGet(AdminRoutes.Calendar, GetCalendarAsync).WithName("AdminCalendar");
        admin.MapPut(AdminRoutes.Calendar, ChangeGameDateAsync).WithName("AdminChangeGameDate");
        admin.MapPut(AdminRoutes.CalendarEvent, OpenEventAsync).WithName("AdminOpenEvent");
        admin.MapPut(AdminRoutes.CalendarHarvest, OpenHarvestAsync).WithName("AdminOpenHarvest");
        admin.MapPut(AdminRoutes.CalendarReplay, ReplayFromLaunchAsync).WithName("AdminReplayFromLaunch");
        admin.MapAccountBalanceAdminEndpoints();
        admin.MapGiftAdminEndpoints();
        admin.MapAccountTransferAdminEndpoints();
        admin.MapNoticeAdminEndpoints();

        return app;
    }

    private static async Task<IResult> GetStatusAsync(
        IServerOverviewService serverOverviewService,
        IOptions<GameProtocolOptions> gameOptions,
        IOptions<MaintenanceOptions> maintenanceOptions)
    {
        var overview = await serverOverviewService.GetAsync();

        return TypedResults.Ok(new ServerStatus(
            Version,
            overview.AccountCount,
            overview.SigningKeyFingerprint,
            gameOptions.Value.ServerHash,
            gameOptions.Value.PreparedCatalogHash,
            maintenanceOptions.Value.IsOn));
    }

    private static async Task<IResult> ListAccountsAsync(IAccountOverviewService accountOverviewService) =>
        TypedResults.Ok((await accountOverviewService.ListAsync())
            .Select(overview => new AccountSummary(
                overview.Player?.UserId.Value,
                overview.Account.XUid.ToString(),
                overview.Account.Uuid.Value,
                overview.Player?.Name,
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
                record.Body,
                record.ClientAddress))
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

    private static async Task<IResult> GetCalendarAsync(ICalendarService calendarService)
    {
        var overview = await calendarService.OverviewAsync();

        return TypedResults.Ok(overview.ToStatus());
    }

    private static async Task<IResult> ChangeGameDateAsync(GameDateChange change, ICalendarService calendarService)
    {
        var overview = await calendarService.ShowDateAsync(change.ToDate());

        return TypedResults.Ok(overview.ToStatus());
    }

    private static async Task<IResult> OpenEventAsync(EventOpening opening, ICalendarService calendarService)
    {
        var overview = await calendarService.OpenEventAsync(opening.MasterQuestEpisodeId);

        return TypedResults.Ok(overview.ToStatus());
    }

    private static async Task<IResult> OpenHarvestAsync(HarvestOpening opening, ICalendarService calendarService)
    {
        var overview = await calendarService.OpenHarvestAsync(opening.MasterLotteryShopId);

        return TypedResults.Ok(overview.ToStatus());
    }

    private static async Task<IResult> ReplayFromLaunchAsync(ICalendarService calendarService)
    {
        var overview = await calendarService.ReplayFromLaunchAsync();

        return TypedResults.Ok(overview.ToStatus());
    }
}
