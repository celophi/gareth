namespace Gareth.Shared;

public sealed record EventPointSummary(
    long MasterPointId,
    string Name,
    int Quantity,
    int MaxLimit,
    bool IsOpen);
