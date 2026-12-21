using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Common;

internal static class MockSourceExtensions
{
    public static SignedRequestMocks MockSignedRequests(this IMockSource source)
    {
        var database = source.Mock<IGameDatabaseProvider>();
        database.Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>())).ReturnsAsync(() => TestDevice.Account);

        var signing = source.Mock<IResponseSigningProvider>();
        signing.Setup(a => a.Sign(It.IsAny<byte[]>())).Returns(() => Defaults.Signature);

        var time = source.Mock<TimeProvider>();
        time.Setup(a => a.GetUtcNow()).Returns(() => Defaults.UtcNow);

        return new SignedRequestMocks(database, signing, time);
    }
}
