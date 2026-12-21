using System.Globalization;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed record UserId
{
    public const long Base = 1_000_000;
    public const long Limit = 1_000_000_000_000_000;

    private UserId(AccountNumber accountNumber)
    {
        AccountNumber = accountNumber;
    }

    public AccountNumber AccountNumber { get; }

    public long Value => Base + AccountNumber.Value;

    public static UserId For(AccountNumber accountNumber) => new(accountNumber);

    public static UserId? From(long value) =>
        value > Base && value < Limit ? new UserId(AccountNumber.From(value - Base)) : null;

    public static UserId Parse(string? text) =>
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value > Base && value < Limit
            ? new UserId(AccountNumber.From(value - Base))
            : throw new GameException(GameErrorType.PlayerIdInvalid);

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
