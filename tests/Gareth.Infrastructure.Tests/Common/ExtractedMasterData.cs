using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.MasterData;

namespace Gareth.Infrastructure.Tests.Common;

internal static class ExtractedMasterData
{
    public static MasterDataProvider Require()
    {
        var directory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "server", "master"));
        GameData.Require(Directory.Exists(directory), $"The extracted master data is not at {directory}.");

        return new MasterDataProvider(new MasterDataOptions { Directory = directory }, GameCalendar.Today);
    }
}
