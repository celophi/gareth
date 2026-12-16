using System.Globalization;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Identity;

public sealed record XUid
{
    public const long Base = 1_000_000_000_000_000;

    private XUid(AccountNumber accountNumber)
    {
        AccountNumber = accountNumber;
    }

    public AccountNumber AccountNumber { get; }

    public long Value => Base + AccountNumber.Value;

    public static XUid For(AccountNumber accountNumber) => new(accountNumber);

    public static XUid Parse(string? text) =>
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value > Base
            ? new XUid(AccountNumber.From(value - Base))
            : throw new GameException(GameErrorType.XUidInvalid);

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
