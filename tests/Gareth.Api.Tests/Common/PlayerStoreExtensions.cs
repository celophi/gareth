using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Common;

internal static class PlayerStoreExtensions
{
    public static void MockPlayerStore(this Mock<IGameDatabaseProvider> database, Func<PlayerDataModel?> load, Action<PlayerDataModel>? save = null)
    {
        database
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => load());
        database
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => save?.Invoke(saved))
            .ReturnsAsync(DocumentSave.Saved);
    }
}
