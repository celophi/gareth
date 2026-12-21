using Gareth.Application.Calendars;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol;

public sealed class RequestCalendar(ICalendarService calendarService)
{
    private GameCalendar? calendar;

    public GameCalendar Calendar
    {
        get => calendar ??= calendarService.Current;
        set => calendar = value;
    }
}
