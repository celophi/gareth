using System.Text.Json.Nodes;
using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Quests;

public sealed record QuestStartResponseViewModel(
    int Code,
    QuestChapterStructViewModel QuestChapter,
    UserStatusStructViewModel UserStatus,
    IReadOnlyList<QuestEpisodeTicketStructViewModel> Tickets,
    IReadOnlyList<object> Items,
    IReadOnlyList<JsonNode> Enemies);
