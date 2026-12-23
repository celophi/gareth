namespace Gareth.Domain.Inventories;

public sealed record GemSpend(int Amount, string Purpose, DateTimeOffset SpentAt);
