namespace Gareth.Application.Inventories;

public sealed record EventPointBalance(long MasterPointId, int Quantity, int Limit, bool IsOpen);
