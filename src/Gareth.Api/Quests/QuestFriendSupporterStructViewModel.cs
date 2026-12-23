using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Friends;

namespace Gareth.Api.Quests;

public sealed record QuestFriendSupporterStructViewModel(
    long UserId,
    int Attribute,
    int SupportCount,
    UserStatusStructViewModel UserStatus,
    IReadOnlyList<CharacterStructViewModel> Characters,
    IReadOnlyList<MemoryGemStructViewModel> MemoryGems,
    IReadOnlyList<EquipmentStructViewModel> Equipments,
    long Score)
{
    public static QuestFriendSupporterStructViewModel From(FriendHelper helper) => new(
        helper.UserId.Value,
        helper.Supporter.Attribute,
        helper.UsesToday,
        UserStatusStructViewModel.From(helper.Status),
        [CharacterStructViewModel.From(helper.Supporter.Character)],
        helper.Supporter.MemoryGem is { } memoryGem ? [MemoryGemStructViewModel.From(memoryGem)] : [],
        [.. helper.Supporter.Equipments.Select(EquipmentStructViewModel.From)],
        helper.Supporter.Power);
}
