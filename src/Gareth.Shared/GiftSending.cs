namespace Gareth.Shared;

public sealed record GiftSending(GiftKind Kind, long ItemId, int Count, long MasterReasonId);
