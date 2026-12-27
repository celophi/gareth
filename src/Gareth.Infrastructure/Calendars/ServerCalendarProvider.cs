using Gareth.Domain.Calendars;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.MasterData;

namespace Gareth.Infrastructure.Calendars;

internal sealed class ServerCalendarProvider(IGameDatabaseProvider database, MasterDataCache masterData) : IServerCalendarProvider
{
    private ServerCalendar _calendar = ServerCalendar.Today;

    public ServerCalendar Calendar => Volatile.Read(ref _calendar);

    public async Task LoadAsync()
    {
        var stored = await database.GetCalendarAsync();
        Volatile.Write(ref _calendar, stored is null ? ServerCalendar.Today : CalendarOf(stored));
    }

    public async Task<bool> TrySaveAsync(ServerCalendar calendar)
    {
        masterData.For(calendar.Current);
        var save = await database.SaveCalendarAsync(new CalendarDataModel
        {
            ShiftWeeks = calendar.Current.Weeks,
            EarlierShiftWeeks = [.. calendar.Earlier.Select(earlier => earlier.Weeks)],
            Version = calendar.Version,
        });
        if (save == DocumentSave.Conflict)
        {
            await LoadAsync();

            return false;
        }

        Volatile.Write(ref _calendar, calendar with { Version = calendar.Version + 1 });

        return true;
    }

    private static ServerCalendar CalendarOf(CalendarDataModel stored) =>
        new(GameCalendar.WeeksBack(stored.ShiftWeeks), [.. stored.EarlierShiftWeeks.Select(GameCalendar.WeeksBack)], stored.Version);
}
