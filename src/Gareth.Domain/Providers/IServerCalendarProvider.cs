using Gareth.Domain.Calendars;

namespace Gareth.Domain.Providers;

public interface IServerCalendarProvider
{
    ServerCalendar Calendar { get; }

    Task<bool> TrySaveAsync(ServerCalendar calendar);
}
