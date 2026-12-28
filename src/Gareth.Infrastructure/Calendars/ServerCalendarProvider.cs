using Gareth.Domain.Calendars;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.MasterData;

namespace Gareth.Infrastructure.Calendars;

internal sealed class ServerCalendarProvider(IGameDatabaseProvider database, MasterDataCache masterData, TimeProvider timeProvider) : IServerCalendarProvider
{
    private ServerCalendar _calendar = ServerCalendar.Today;

    public ServerCalendar Calendar => Volatile.Read(ref _calendar);

    public async Task LoadAsync()
    {
        while (!await ShowStoredAsync())
        {
            var hasPlayers = await database.CountAccountsAsync() > 0;
            if (await TrySaveAsync(ServerCalendar.OfServer(hasPlayers, timeProvider.GetUtcNow())))
            {
                return;
            }
        }
    }

    public async Task<bool> TrySaveAsync(ServerCalendar calendar)
    {
        masterData.For(calendar.Current);
        var save = await database.SaveCalendarAsync(new CalendarDataModel
        {
            ShiftWeeks = calendar.Current.Weeks,
            EarlierShiftWeeks = [.. calendar.Earlier.Select(earlier => earlier.Weeks)],
            IsReplaying = calendar.IsReplaying,
            Version = calendar.Version,
        });
        if (save == DocumentSave.Conflict)
        {
            await ShowStoredAsync();

            return false;
        }

        Volatile.Write(ref _calendar, calendar with { Version = calendar.Version + 1 });

        return true;
    }

    private async Task<bool> ShowStoredAsync()
    {
        var stored = await database.GetCalendarAsync();
        if (stored is not null)
        {
            Volatile.Write(ref _calendar, CalendarOf(stored));
        }

        return stored is not null;
    }

    private static ServerCalendar CalendarOf(CalendarDataModel stored) =>
        new(GameCalendar.WeeksBack(stored.ShiftWeeks), [.. stored.EarlierShiftWeeks.Select(GameCalendar.WeeksBack)], stored.Version)
        {
            IsReplaying = stored.IsReplaying,
        };
}
