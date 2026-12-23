namespace Gareth.Api.Ggl;

public sealed record TransactionHistoryEntryViewModel(int Offset, int Limit, bool HasNext, IReadOnlyList<TransactionViewModel> Transactions);
