using System.Globalization;

namespace Gareth.Domain.SharedKernel;

public sealed record AccountNumber
{
    private AccountNumber(long value)
    {
        Value = value;
    }

    public long Value { get; }

    public static AccountNumber From(long value) =>
        value > 0 ? new AccountNumber(value) : throw new ArgumentOutOfRangeException(nameof(value), value, "An account number is positive.");

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
