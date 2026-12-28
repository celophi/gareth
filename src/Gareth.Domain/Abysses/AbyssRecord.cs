using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Abysses;

public sealed record AbyssRecord(
    long MasterAbyssId,
    bool IsChallenging,
    bool IsSectionStarted,
    int ClearedSectionQuestNumber,
    int BossDamage,
    int QuestStage,
    long MaxMasterQuestChapterId,
    long CursorMasterQuestChapterId,
    long CheckpointMasterQuestChapterId,
    DateTimeOffset? StartedAt,
    int ChallengeCount,
    int RecoveryChallengeCount,
    int DailyRecoveryChallengeCount,
    DateTimeOffset? LastChallengedAt,
    DateTimeOffset? LastRecoveredAt,
    IReadOnlyList<AbyssCharacterUse> Characters)
{
    public const int FirstQuestStage = 1;

    public static AbyssRecord Fresh(AbyssMasterInfo abyss) => new(
        abyss.MasterAbyssId,
        false,
        false,
        0,
        0,
        FirstQuestStage,
        0,
        0,
        0,
        null,
        0,
        0,
        0,
        null,
        null,
        []);

    public int RemainingChallengeCount(AbyssMasterInfo abyss) => abyss.MaxChallengeCount - ChallengeCount + RecoveryChallengeCount;

    public AbyssRecord TicketOn(DateTimeOffset now, GameRegion region)
    {
        var lastTicketAt = new[] { LastChallengedAt, LastRecoveredAt }.Max();

        return lastTicketAt is { } last && region.GameDateOf(last) < region.GameDateOf(now)
            ? this with { ChallengeCount = 0, RecoveryChallengeCount = 0, DailyRecoveryChallengeCount = 0 }
            : this;
    }

    public AbyssRecord BackToCheckpoint() => this with
    {
        IsChallenging = false,
        IsSectionStarted = false,
        BossDamage = 0,
        QuestStage = FirstQuestStage,
        CursorMasterQuestChapterId = CheckpointMasterQuestChapterId,
        Characters = [],
    };

    public AbyssRecord Using(IEnumerable<QuestPartyMember> members) =>
        this with
        {
            Characters = [
                .. members
                    .Where(member => !string.IsNullOrEmpty(member.CharacterId))
                    .DistinctBy(member => member.CharacterId)
                    .Select(member => Characters.FirstOrDefault(use => use.CharacterId == member.CharacterId) is { } use
                        ? use with { UseCount = use.UseCount + 1 }
                        : new AbyssCharacterUse(member.CharacterId, member.MasterCharacterId, 1))
                    .UnionBy(Characters, use => use.CharacterId),
            ],
        };
}
