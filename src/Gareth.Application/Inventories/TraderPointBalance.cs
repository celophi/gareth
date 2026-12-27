namespace Gareth.Application.Inventories;

public sealed record TraderPointBalance(long MasterLotteryPointItemId, string ReleaseLabel, int Quantity, int Limit, bool IsOpen);
