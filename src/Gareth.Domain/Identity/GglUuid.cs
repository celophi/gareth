using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Identity;

public sealed record GglUuid
{
    private GglUuid(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static GglUuid New(Guid guid) => new(guid.ToString("N"));

    public static GglUuid Parse(string? text) =>
        string.IsNullOrWhiteSpace(text) ? throw new GameException(GameErrorType.RequestorMissing) : new GglUuid(text.Trim());

    public override string ToString() => Value;
}
