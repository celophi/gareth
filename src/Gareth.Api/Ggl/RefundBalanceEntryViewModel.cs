namespace Gareth.Api.Ggl;

public sealed record RefundBalanceEntryViewModel(long BalanceChargeGem, long BalanceFreeGem, long BalanceTotalGem, string PaybackCode);
