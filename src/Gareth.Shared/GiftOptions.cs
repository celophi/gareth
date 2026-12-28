namespace Gareth.Shared;

public sealed record GiftOptions(IReadOnlyList<GiftOption> Gifts, IReadOnlyList<GiftReasonOption> Reasons);
