using Gareth.Domain.Identity;
using Gareth.Domain.Providers;

namespace Gareth.Application.Operations;

internal sealed class ServerOverviewService(
    IDeviceAccountRepository deviceAccountRepository,
    ISigningKeyProvider signingKeyProvider) : IServerOverviewService
{
    public async Task<ServerOverview> GetAsync() =>
        new(await deviceAccountRepository.CountAsync(), signingKeyProvider.PublicKeyFingerprint);
}
