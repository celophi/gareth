using Gareth.Application.Parties;
using Gareth.Application.Quests;
using Gareth.Domain.Abysses;
using Gareth.Domain.Characters;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Quests;

namespace Gareth.Application.Players;

public sealed record PlayerSave(
    Player Player,
    IReadOnlyList<WeaponLevel> WeaponLevels,
    IReadOnlyList<LinkLevel> LinkLevels,
    PlayerParties Parties,
    IReadOnlyList<QuestChapterView> QuestChapters,
    IReadOnlyList<AbyssRecord> Abysses,
    IReadOnlyList<RankingParty> RankingParties,
    ResumableQuest? Quest,
    DateTimeOffset SignedInAt);
