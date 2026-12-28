namespace Gareth.Shared;

public sealed record GiftOption(GiftKind Kind, long ItemId, string Name, string Category, int MostAtOnce);
