using Gareth.Domain.Players;

namespace Gareth.Api.Protocol;

public static class GamePlayerId
{
    private static readonly object Key = new();

    public static UserId PlayerId(this HttpRequest request)
    {
        if (request.HttpContext.Items.TryGetValue(Key, out var known) && known is UserId userId)
        {
            return userId;
        }

        var parsed = UserId.Parse(request.Headers[GameHeaders.PlayerId].FirstOrDefault());
        request.HttpContext.Items[Key] = parsed;

        return parsed;
    }
}
