using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Calendars;

public sealed record ScheduledEvent(EventScheduleMasterInfo Event, bool IsOpen, GameCalendar? Opening);
