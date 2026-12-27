using Gareth.Application.Players;
using Gareth.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Gareth.Api.Admin;

public static class AdminAccountTransferEndpoints
{
    private const int RequestAroundFileBytes = 1024 * 1024;

    public static IEndpointRouteBuilder MapAccountTransferAdminEndpoints(this IEndpointRouteBuilder admin)
    {
        admin.MapGet(AdminRoutes.AccountExport, ExportAsync).WithName("AdminExportAccount");
        admin.MapPost(AdminRoutes.AccountImport, ImportAsync).WithName("AdminImportAccountPlayer")
            .WithMetadata(new RequestSizeLimitAttribute(PlayerTransferPackage.MaxFileBytes + RequestAroundFileBytes));

        return admin;
    }

    private static async Task<IResult> ExportAsync(long userId, HttpContext context, IPlayerTransferService transfers)
    {
        var file = await transfers.ExportAsync(userId);
        context.Response.Headers.CacheControl = "no-store";
        return TypedResults.Ok(file.ToPackage());
    }

    private static async Task<IResult> ImportAsync(
        long userId, AccountPlayerImportRequest request, HttpContext context, IPlayerTransferService transfers)
    {
        var imported = await transfers.ImportAsync(userId, request.ToFile(), request.ExpectedTargetVersion);
        context.Response.Headers.CacheControl = "no-store";
        return TypedResults.Ok(imported.ToImportSummary());
    }
}
