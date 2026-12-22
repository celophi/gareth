using System.Text.Json;
using Gareth.Api.Protocol;
using Gareth.Application.Identity;
using Gareth.Application.Players;
using Gareth.Domain.Identity;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Ggl;

public static class GglMigrationEndpoints
{
    private const string RenewQuery = "renew";

    public static IEndpointRouteBuilder MapGglMigrationEndpoints(this IEndpointRouteBuilder app)
    {
        var migration = app.MapGglGroup("/migration").WithTags("GGL");

        migration.MapMethods("/code", [HttpMethods.Get, HttpMethods.Post], IssueCodeAsync).WithName("GglMigrationCode");
        migration.MapPost("/password/register", RegisterPasswordAsync).WithName("GglMigrationPassword");
        migration.MapPost("/code/verify", VerifyAsync).WithName("GglMigrationVerify");
        migration.MapPost(string.Empty, MigrateAsync).WithName("GglMigration");

        return app;
    }

    private static async Task<IResult> IssueCodeAsync(HttpRequest request, IIdentityService identityService, IDataTransferService dataTransferService)
    {
        var account = await GglAuthEndpoints.AuthenticateAsync(request, identityService);
        var transfer = await dataTransferService.IssueCodeAsync(account, request.Query[RenewQuery] == "1");

        return TypedResults.Json(new GglMigrationCodeResponseViewModel(transfer.Code), GglJson.Options);
    }

    private static async Task<IResult> RegisterPasswordAsync(
        HttpRequest request,
        IIdentityService identityService,
        IDataTransferService dataTransferService)
    {
        request.EnableBuffering();
        var account = await GglAuthEndpoints.AuthenticateAsync(request, identityService);
        request.Body.Position = 0;
        var payload = await ReadAsync<GglMigrationPasswordRequestViewModel>(request);

        await dataTransferService.SetPasswordAsync(account, payload.MigrationPassword);

        return TypedResults.Json(new GglResultResponseViewModel(), GglJson.Options);
    }

    private static async Task<IResult> VerifyAsync(
        GglRequest<GglMigrationVerifyRequestViewModel> request,
        IDataTransferService dataTransferService,
        IPlayerService playerService)
    {
        var transfer = await dataTransferService.VerifyAsync(request.Payload.MigrationCode, request.Payload.MigrationPassword);
        var verification = transfer.Verification!;
        var gems = await playerService.GemsOfAsync(transfer.Number);

        return TypedResults.Json(
            new GglMigrationVerifyResponseViewModel(
                verification.Token,
                verification.Uuid.Value,
                XUid.For(transfer.Number).ToString(),
                gems),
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

    private static async Task<T> ReadAsync<T>(HttpRequest request)
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<T>(request.Body, GglJson.Options, request.HttpContext.RequestAborted)
                ?? throw new GameException(GameErrorType.TransferPasswordInvalid);
        }
        catch (JsonException)
        {
            throw new GameException(GameErrorType.TransferPasswordInvalid);
        }
    }
}
