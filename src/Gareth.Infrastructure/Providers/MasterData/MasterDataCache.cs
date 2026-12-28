using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed class MasterDataCache(MasterDataOptions options)
{
    private readonly Lock _building = new();
    private Loaded? _loaded;

    public IMasterDataProvider For(GameCalendar calendar)
    {
        if (Volatile.Read(ref _loaded) is { } loaded && loaded.Calendar == calendar)
        {
            return loaded.Provider;
        }

        lock (_building)
        {
            if (_loaded is not { } current || current.Calendar != calendar)
            {
                MasterDataCheck.Ensure(options.Directory, MasterDataProvider.Tables);
                Volatile.Write(ref _loaded, new Loaded(calendar, new MasterDataProvider(options, calendar)));
            }

            return _loaded!.Provider;
        }
    }

    private sealed record Loaded(GameCalendar Calendar, MasterDataProvider Provider);
}
