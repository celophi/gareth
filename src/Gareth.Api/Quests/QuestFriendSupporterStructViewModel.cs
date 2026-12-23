using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Friends;
using Gareth.Domain.Parties;
using Gareth.Domain.Providers;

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
    public static QuestFriendSupporterStructViewModel From(FriendHelper helper, IMasterDataProvider masterDataProvider) => new(
        helper.UserId.Value,
        helper.Supporter.Attribute,
        helper.UsesToday,
        UserStatusStructViewModel.From(helper.Status),
        [CharacterStructViewModel.From(helper.Supporter.Character)],
        helper.Supporter.MemoryGem is { } memoryGem ? [MemoryGemStructViewModel.From(memoryGem)] : [],
        [.. helper.Supporter.Equipments.Select(EquipmentStructViewModel.From)],
        CombatPowerCalculator.Calculate(
            helper.Supporter.Character.Record,
            helper.Supporter.Equipments,
            helper.Supporter.MemoryGem,
            masterDataProvider));
}
