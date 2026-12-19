namespace Gareth.Api.Protocol.ViewModels;

public sealed record GemStructViewModel(int ChargeAmount, int FreeAmount)
{
    public static IReadOnlyList<GemStructViewModel> BalanceOf(int? gems) => gems is { } free ? [new GemStructViewModel(0, free)] : [];
}
