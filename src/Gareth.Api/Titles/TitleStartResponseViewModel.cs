using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Titles;

public sealed record TitleStartResponseViewModel(
    int Code,
    UserStatusStructViewModel UserStatus,
    IReadOnlyList<object> IgnoreMasters,
    IReadOnlyList<object> Announcements);
