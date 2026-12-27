using System.Globalization;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Ggl;

public sealed record GglHistoryPageRequest(int? Offset, int? Limit)
{
    public static ValueTask<GglHistoryPageRequest?> BindAsync(HttpContext context) =>
        ValueTask.FromResult<GglHistoryPageRequest?>(new(NumberOf(context.Request, "offset"), NumberOf(context.Request, "limit")));

    private static int? NumberOf(HttpRequest request, string name) =>
        !request.Query.TryGetValue(name, out var value) ? null
        : int.TryParse(value.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number
        : throw new GameException(GameErrorType.PaymentHistoryPageInvalid, $"The {name} '{value}' is not a whole number.");
}
