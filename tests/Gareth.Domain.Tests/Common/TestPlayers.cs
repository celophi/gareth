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
using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;
using Gareth.Domain.Tutorials;

namespace Gareth.Domain.Tests.Common;

public static class TestPlayers
{
    public static PlayerParts Parts => new()
    {
        Number = AccountNumber.From(Defaults.AccountNumber),
        Version = 0,
        RegisteredAt = Defaults.RegisteredAt,
        Profile = PlayerProfile.Unnamed,
        Region = GameRegion.Americas,
        Rank = UserRank.Starting,
        TutorialLog = TutorialLog.Empty,
        Wallet = Wallet.Empty,
        Armory = Armory.Empty,
        Roster = Roster.Empty,
        PartyBook = PartyBook.Starter,
        QuestLog = QuestLog.Empty,
        StaminaBars = StaminaBars.Full,
        GiftBox = GiftBox.Empty,
        LotteryBook = new LotteryBook([]),
        ExchangeLedger = ExchangeLedger.Empty,
        LoginBonusCalendar = LoginBonusCalendar.Empty,
        MemoryGemCase = MemoryGemCase.Empty,
        MissionLog = MissionLog.Empty,
        AbyssLog = AbyssLog.Empty,
        TicketBook = EpisodeTicketBook.Empty,
        RankingLog = RankingLog.Empty,
        LinkLevelBook = LinkLevelBook.Empty,
        WeaponLevelBook = WeaponLevelBook.Empty,
        HelperLog = HelperLog.Empty,
        Invitation = Invitation.Empty,
    };

    public static Player With(Func<PlayerParts, PlayerParts>? change = null) => Player.Reconstitute(change is null ? Parts : change(Parts));
}
