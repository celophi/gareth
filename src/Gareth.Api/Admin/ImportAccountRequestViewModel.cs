namespace Gareth.Api.Admin;

public sealed record ImportAccountRequestViewModel(
    string? Uuid = null,
    long? AccountNumber = null,
    string? DeviceId = null,
    string? DevicePublicKey = null);
