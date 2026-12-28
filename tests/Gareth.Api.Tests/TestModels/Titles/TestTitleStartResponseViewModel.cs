using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Titles;

public sealed record TestTitleStartResponseViewModel
{
    public int Code { get; init; }

    public TestUserStatusViewModel UserStatus { get; init; } = default!;

    public List<object> IgnoreMasters { get; init; } = [];

    public List<object> Announcements { get; init; } = [];
}
