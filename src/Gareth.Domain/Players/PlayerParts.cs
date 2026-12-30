using Gareth.Domain.Abysses;
using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Exchanges;
using Gareth.Domain.Friends;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.Invites;
using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Lotteries;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Missions;
using Gareth.Domain.Parties;
using Gareth.Domain.Quests;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;
using Gareth.Domain.Tutorials;

namespace Gareth.Domain.Players;

public sealed record PlayerParts
{
    public required AccountNumber Number { get; init; }

    public required long Version { get; init; }

    public required DateTimeOffset RegisteredAt { get; init; }

    public required PlayerProfile Profile { get; init; }

    public required GameRegion Region { get; init; }

    public required UserRank Rank { get; init; }

    public required TutorialLog TutorialLog { get; init; }

    public required Wallet Wallet { get; init; }

    public required Armory Armory { get; init; }

    public required Roster Roster { get; init; }

    public required PartyBook PartyBook { get; init; }

    public required QuestLog QuestLog { get; init; }

    public required StaminaBars StaminaBars { get; init; }

    public required GiftBox GiftBox { get; init; }

    public bool LaunchBonusesIssued { get; init; }

    public required LotteryBook LotteryBook { get; init; }

    public required ExchangeLedger ExchangeLedger { get; init; }

    public required LoginBonusCalendar LoginBonusCalendar { get; init; }

    public required MemoryGemCase MemoryGemCase { get; init; }

    public required MissionLog MissionLog { get; init; }

    public required AbyssLog AbyssLog { get; init; }

    public required EpisodeTicketBook TicketBook { get; init; }

    public required RankingLog RankingLog { get; init; }

    public required LinkLevelBook LinkLevelBook { get; init; }

    public required WeaponLevelBook WeaponLevelBook { get; init; }

    public required HelperLog HelperLog { get; init; }

    public required Invitation Invitation { get; init; }
}
