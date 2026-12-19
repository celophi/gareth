using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Quests;

public sealed record QuestContinueResponseViewModel(int Code, int RemainingContinueCount, GemStructViewModel Gem);
