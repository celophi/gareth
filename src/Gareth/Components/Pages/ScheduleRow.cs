using Microsoft.AspNetCore.Components;

namespace Gareth.Components.Pages;

public sealed record ScheduleRow(string Name, string? Hint, DateTimeOffset OpenAt, DateTimeOffset? CloseAt, bool IsOpen, bool CanOpen, EventCallback Open);
