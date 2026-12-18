namespace Gareth.Api.Ggl;

public sealed record GglEntryResponseViewModel<TEntry>(TEntry Entry)
{
    public string Result { get; init; } = "OK";

    public int Code { get; init; }

    public string Message { get; init; } = string.Empty;

    public TEntry Entry { get; init; } = Entry;
}
