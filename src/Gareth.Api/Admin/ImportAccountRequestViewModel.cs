using Gareth.Domain.Identity;

namespace Gareth.Api.Admin;

public record ImportAccountRequestViewModel(
    string? Uuid,
    long? AccountNumber,
    string? DeviceId,
    string? DevicePublicKey);
