using Gareth.Domain.Identity;

namespace Gareth.Api.Admin;

public sealed record ImportAccountRequestViewModel(
    string? Uuid,
    long? AccountNumber,
    string? DeviceId,
    string? DevicePublicKey);
