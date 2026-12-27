using Gareth.Api.Protocol;
using Gareth.Application.Identity;
using Gareth.Domain.Identity;

namespace Gareth.Api.Ggl;

public static class GglMigrationEndpoints
{
    public static IEndpointRouteBuilder MapGglMigrationEndpoints(this IEndpointRouteBuilder app)
    {
        var migration = app.MapGglGroup("/migration").WithTags("GGL");

        migration.MapMethods("/code", [HttpMethods.Get, HttpMethods.Post], IssueCodeAsync).WithName("GglMigrationCode");
        migration.MapPost("/password/register", RegisterPasswordAsync).WithName("GglMigrationPassword");
        migration.MapPost("/code/verify", VerifyAsync).WithName("GglMigrationVerify");
        migration.MapPost(string.Empty, MigrateAsync).WithName("GglMigration");

        return app;
    }

    private static async Task<IResult> IssueCodeAsync(
        GglMigrationCodeRequest request, GglCaller caller, IDataTransferService dataTransferService)
    {
        var transfer = await dataTransferService.IssueCodeAsync(caller.Account, request.IsRenewal);

        return TypedResults.Json(new GglMigrationCodeResponseViewModel(transfer.Code), GglJson.Options);
    }

    private static async Task<IResult> RegisterPasswordAsync(
        GglCaller caller, GglMigrationPasswordRequestViewModel request, IDataTransferService dataTransferService)
    {
        await dataTransferService.SetPasswordAsync(caller.Account, request.MigrationPassword);

        return TypedResults.Json(new GglResultResponseViewModel(), GglJson.Options);
    }

    private static async Task<IResult> VerifyAsync(
        GglRequest<GglMigrationVerifyRequestViewModel> request,
        IDataTransferService dataTransferService)
    {
        var verified = await dataTransferService.VerifyAsync(request.Payload.MigrationCode, request.Payload.MigrationPassword);

        return TypedResults.Json(
            new GglMigrationVerifyResponseViewModel(
                verified.Verification.Token,
                verified.Verification.Uuid.Value,
                XUid.For(verified.Number).ToString(),
                verified.Gems),
            GglJson.Options);
    }

    private static async Task<IResult> MigrateAsync(
        GglRequest<GglMigrationRequestViewModel> request,
        IDataTransferService dataTransferService)
    {
        await dataTransferService.CompleteAsync(
            request.Payload.MigrationToken,
            request.Payload.SrcUuid,
            request.Payload.DeviceId,
            request.Payload.Token);

        return TypedResults.Json(new GglResultResponseViewModel(), GglJson.Options);
    }
}
