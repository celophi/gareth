using Gareth.Application.Operations;
using Gareth.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Gareth.Api.Admin;

public static class AdminAccountTransferEndpoints
{
    public static IEndpointRouteBuilder MapAccountTransferAdminEndpoints(this IEndpointRouteBuilder admin)
    {
        admin.MapGet(AdminRoutes.AccountExport, ExportAsync).WithName("AdminExportAccount");
        admin.MapPost(AdminRoutes.AccountImport, ImportAsync).WithName("AdminImportAccountPlayer")
            .WithMetadata(new RequestSizeLimitAttribute(22 * 1024 * 1024));

        return admin;
    }

    private static async Task<IResult> ExportAsync(long userId, HttpContext context, IAccountPlayerTransferService transfers)
    {
        var package = await transfers.ExportAsync(userId);
        context.Response.Headers.CacheControl = "no-store";
        return TypedResults.Ok(package.ToPackage());
    }

    private static async Task<IResult> ImportAsync(
        long userId, AccountPlayerImportRequest request, HttpContext context, IAccountPlayerTransferService transfers)
    {
        var imported = await transfers.ImportAsync(userId, request.ToData(), request.ExpectedTargetVersion);
        context.Response.Headers.CacheControl = "no-store";
        return TypedResults.Ok(imported.ToSummary(userId));
    }
}
