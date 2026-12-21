using Gareth.Domain.Calendars;

namespace Gareth.Domain.Providers;

public interface IServerCalendarProvider
{
    ServerCalendar Calendar { get; }

    Task SaveAsync(ServerCalendar calendar);
}
