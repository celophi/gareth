using System.Text.Json;
using Gareth.Api.Protocol;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Maintenance;

public static class MaintenanceEndpoints
{
    public static IEndpointRouteBuilder MapMaintenanceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/maintenance", GetMaintenance).WithTags("Maintenance").WithName("GetMaintenance");

        return app;
    }

    private static IResult GetMaintenance(IOptions<MaintenanceOptions> options)
    {
        var maintenance = options.Value;
        var json = JsonSerializer.SerializeToUtf8Bytes(
            new MaintenanceViewModel(maintenance.Enabled, maintenance.Start, maintenance.End, maintenance.Region, [], [string.Empty], [string.Empty], [string.Empty]),
            GameJson.Options);

        return TypedResults.Bytes(MaintenanceCodec.Apply(json), "application/octet-stream");
    }
}
