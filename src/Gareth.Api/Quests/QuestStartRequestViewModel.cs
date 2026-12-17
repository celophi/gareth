using System.Text.Json;
using System.Text.Json.Nodes;
using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Players;

namespace Gareth.Api.Quests;

public sealed record QuestStartRequestViewModel(
    long MasterQuestChapterId,
    IReadOnlyList<JsonElement>? Enemies,
    bool? IsRetry,
    string? Hdr);
