using Gareth.Api.Abysses;
using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Tests.Behavioral.Abysses;

public partial class AbyssSpecification
{
    [Fact(DisplayName = "Abyss giveup should send the run back at the last checkpoint with the allies freed")]
    public async Task Test4()
    {
        Given("a run past floor 10 with an ally used");
        _player = _player with
        {
            Abysses =
            [
                Abyss() with
                {
                    IsChallenging = true,
                    IsSectionStarted = true,
                    ClearedSectionQuestNumber = 1,
                    MaxMasterQuestChapterId = Floor12Id,
                    CursorMasterQuestChapterId = Floor12Id,
                    CheckpointMasterQuestChapterId = Floor10Id,
                    StartedAt = Defaults.UtcNowUnixSeconds,
                    ChallengeCount = 1,
                    LastChallengedAt = Defaults.UtcNowUnixSeconds,
                    Characters = [new() { CharacterId = "c00000001", MasterCharacterId = 600210204001, UseCount = 1 }],
                },
            ],
        };

        When("I retreat");
        var response = await PostAsync("/api/abyss/giveup");

        Then("I expect the run over at floor 10 and no allies in use");
        await response.ShouldBeOkWithGameResponseAsync(new AbyssGiveupResponseViewModel(
            0,
            new AbyssStructViewModel(AbyssId, false, false, 1, 0, 1, Floor12Id, Floor10Id, Defaults.UtcNowGameTime),
            []));
    }
}
