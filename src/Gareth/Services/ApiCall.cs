using System.Net;

namespace Gareth.Services;

public static class ApiCall
{
    public static Task<string?> LoadAsync(string failure, Func<Task> load, params (HttpStatusCode Status, string Message)[] known) =>
        RunAsync(load, known, status => status == HttpStatusCode.GatewayTimeout
            ? $"{failure} The server took too long to answer. Reload the page to try again."
            : $"{failure} Is the API running, and is the admin key right?");

    public static Task<string?> ChangeAsync(string failure, Func<Task> change, params (HttpStatusCode Status, string Message)[] known) =>
        RunAsync(change, known, status => status == HttpStatusCode.GatewayTimeout
            ? "The server took too long to answer, so the change may or may not be saved. Reload the page to check before you try again."
            : $"{failure} Is the API running?");

    private static async Task<string?> RunAsync(
        Func<Task> call, (HttpStatusCode Status, string Message)[] known, Func<HttpStatusCode?, string> messageOf)
    {
        try
        {
            await call();

            return null;
        }
        catch (HttpRequestException exception)
        {
            return known.FirstOrDefault(answer => answer.Status == exception.StatusCode).Message
                ?? (exception.StatusCode == HttpStatusCode.BadRequest ? exception.Message : messageOf(exception.StatusCode));
        }
    }
}
