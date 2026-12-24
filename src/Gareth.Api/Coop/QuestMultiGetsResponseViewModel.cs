namespace Gareth.Api.Coop;

public sealed record QuestMultiGetsResponseViewModel(int Code, IReadOnlyList<QuestMultiRoomStructViewModel> Rooms);
