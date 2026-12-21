using System.Text.Json;
using System.Text.Json.Nodes;
using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Players;

namespace Gareth.Api.Quests;

public sealed record QuestStartResponseViewModel(
    int Code,
    QuestChapterStructViewModel QuestChapter,
    UserStatusViewModel UserStatus,
    IReadOnlyList<QuestEpisodeTicketStructViewModel> Tickets,
    IReadOnlyList<object> Items,
    IReadOnlyList<JsonNode> Enemies);
