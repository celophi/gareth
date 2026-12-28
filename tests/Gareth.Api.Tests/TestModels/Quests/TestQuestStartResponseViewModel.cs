using System.Text.Json;
using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestStartResponseViewModel
{
    public required int Code { get; init; }

    public required TestQuestChapterViewModel QuestChapter { get; init; }

    public required TestUserStatusViewModel UserStatus { get; init; }

    public required IReadOnlyList<TestQuestEpisodeTicketViewModel> Tickets { get; init; }

    public required IReadOnlyList<object> Items { get; init; }

    public required IReadOnlyList<JsonElement> Enemies { get; init; }
}
