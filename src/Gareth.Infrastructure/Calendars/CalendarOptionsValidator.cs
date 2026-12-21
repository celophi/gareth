using Microsoft.Extensions.Options;

namespace Gareth.Infrastructure.Calendars;

public sealed class CalendarOptionsValidator : IValidateOptions<CalendarOptions>
{
    public ValidateOptionsResult Validate(string? name, CalendarOptions options) =>
        options.ShiftWeeks is >= 0 and <= CalendarOptions.MaxShiftWeeks
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"Set Calendar:ShiftWeeks to a number of weeks from 0 to {CalendarOptions.MaxShiftWeeks}.");
}
