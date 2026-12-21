using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Common;

internal sealed record SignedRequestMocks(
    Mock<IGameDatabaseProvider> Database,
    Mock<IResponseSigningProvider> Signing,
    Mock<TimeProvider> Time);
