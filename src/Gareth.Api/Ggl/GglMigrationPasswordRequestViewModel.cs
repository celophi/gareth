using System.Text.Json;

namespace Gareth.Api.Ggl;

public sealed record GglMigrationPasswordRequestViewModel(string? MigrationPassword)
{
    private static readonly GglMigrationPasswordRequestViewModel Unreadable = new((string?)null);

    public static async ValueTask<GglMigrationPasswordRequestViewModel?> BindAsync(HttpContext context)
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<GglMigrationPasswordRequestViewModel>(
                context.Request.Body, GglJson.Options, context.RequestAborted) ?? Unreadable;
        }
        catch (JsonException)
        {
            return Unreadable;
        }
    }
}
