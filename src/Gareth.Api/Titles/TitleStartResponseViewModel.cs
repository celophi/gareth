using Gareth.Api.Users;

namespace Gareth.Api.Titles;

public sealed record TitleStartResponseViewModel(
    int Code,
    UserStatusViewModel UserStatus,
    IReadOnlyList<object> IgnoreMasters,
    IReadOnlyList<object> Announcements);
