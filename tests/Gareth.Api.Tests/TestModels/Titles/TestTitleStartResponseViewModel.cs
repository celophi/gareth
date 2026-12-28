using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Titles;

public sealed record TestTitleStartResponseViewModel
{
    public required int Code { get; init; }

    public required TestUserStatusViewModel UserStatus { get; init; }

    public required IReadOnlyList<object> IgnoreMasters { get; init; }

    public required IReadOnlyList<object> Announcements { get; init; }
}
