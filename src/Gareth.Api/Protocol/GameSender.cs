using System.Globalization;
using Gareth.Domain.Identity;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol;

public static class GameSender
{
    public static AccountNumber AccountNumberOf(HttpRequest request)
    {
        var playerId = request.Headers[GameHeaders.PlayerId].FirstOrDefault();

        return IsXUid(playerId) ? XUid.Parse(playerId).AccountNumber : UserId.Parse(playerId).AccountNumber;
    }

    private static bool IsXUid(string? playerId) =>
        long.TryParse(playerId, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value > XUid.Base;
}
