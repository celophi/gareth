using Gareth.Domain.Coop;

namespace Gareth.Api.Coop;

public sealed record QuestMultiRoomResponseViewModel(int Code, QuestMultiRoomStructViewModel Room)
{
    public static QuestMultiRoomResponseViewModel From(CoopRoom room, CoopOptions options) =>
        new(0, QuestMultiRoomStructViewModel.From(room, options.PhotonAppId ?? string.Empty));
}
