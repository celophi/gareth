namespace Gareth.Application.Inventories;

public sealed record EventPointBalance(
    long MasterPointId,
    string ReleaseLabel,
    bool IsHard,
    int Quantity,
    int Limit,
    bool IsOpen);
