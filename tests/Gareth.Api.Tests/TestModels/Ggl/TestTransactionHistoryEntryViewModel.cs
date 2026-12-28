using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestTransactionHistoryEntryViewModel
{
    public required int Offset { get; init; }

    public required int Limit { get; init; }

    [JsonPropertyName("has_next")]
    public required bool HasNext { get; init; }

    public required IReadOnlyList<TestTransactionViewModel> Transactions { get; init; }
}
