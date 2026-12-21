namespace Gareth.Api.Quests;

public sealed record QuestMultiGetsResponseViewModel(int Code, IReadOnlyList<object> Rooms);
