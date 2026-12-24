using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Quests;

namespace Gareth.Api.Quests;

public static class QuestFinishReward
{
    public static RewardStructViewModel Of(QuestFinishOutcome outcome) =>
        RewardStructViewModel.Empty.WithRewards(outcome.Granted).WithGrantedCharacters(outcome.Granted.Characters, outcome.OwnedWeapons) with
        {
            Characters =
            [
                .. outcome.GrownCharacters.Select(CharacterStructViewModel.From),
                .. outcome.Granted.Characters.Select(CharacterStructViewModel.From),
            ],
            LinkLevels = [.. outcome.Bonds.LinkLevels.Select(LinkLevelStructViewModel.From)],
            WeaponLevels = [.. (outcome.Granted.Characters.Count > 0 ? outcome.OwnedWeapons.Levels : outcome.Bonds.WeaponLevels)
                .Select(WeaponLevelStructViewModel.From)],
        };
}
