using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Calendars;

public sealed record ScheduledHarvest(HarvestScheduleMasterInfo Harvest, bool IsOpen, GameCalendar? Opening);
