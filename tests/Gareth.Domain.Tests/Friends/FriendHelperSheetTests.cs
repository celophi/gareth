using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Friends;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Domain.Tests.Friends;

public class FriendHelperSheetTests
{
    private const string Avatar = "c00000001";
    private const string SecondStarter = "c00000002";
    private const string GoneCharacter = "c00000099";

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    [Fact(DisplayName = "Friend helper sheet should offer the character in the support slot of the asked attribute")]
    public void Test1()
    {
        Given("a friend whose Fire slot holds their second starter, whose Earth slot holds a character they no longer have, and no other slot is set");
        var sheet = Sheet(new PartyBook(null, 1, supportSlots: [Slot(4, SecondStarter), Slot(5, GoneCharacter)]));

        When("I ask for its Fire helper");
        var fire = sheet.SupporterFor(4, _masterDataProviderMock.Object);

        Then("I expect the second starter for Fire, with no gem or equipment");
        fire.Attribute.Should().Be(4);
        fire.Character.Record.CharacterId.Should().Be(SecondStarter);
        fire.MemoryGem.Should().BeNull();
        fire.Equipments.Should().BeEmpty();
    }

    [Fact(DisplayName = "Friend helper sheet should offer the avatar when the asked attribute's slot is unset")]
    public void Test2()
    {
        Given("a friend whose Fire slot holds their second starter, whose Earth slot holds a character they no longer have, and no other slot is set");
        var sheet = Sheet(new PartyBook(null, 1, supportSlots: [Slot(4, SecondStarter), Slot(5, GoneCharacter)]));

        When("I ask for its Water helper");
        var water = sheet.SupporterFor(2, _masterDataProviderMock.Object);

        Then("I expect the avatar for the unset Water slot");
        water.Attribute.Should().Be(2);
        water.Character.Record.CharacterId.Should().Be(Avatar);
    }

    [Fact(DisplayName = "Friend helper sheet should offer the avatar when the asked attribute's slot holds a character the friend no longer has")]
    public void Test3()
    {
        Given("a friend whose Fire slot holds their second starter, whose Earth slot holds a character they no longer have, and no other slot is set");
        var sheet = Sheet(new PartyBook(null, 1, supportSlots: [Slot(4, SecondStarter), Slot(5, GoneCharacter)]));

        When("I ask for its Earth helper");
        var earth = sheet.SupporterFor(5, _masterDataProviderMock.Object);

        Then("I expect the avatar for the gone Earth one");
        earth.Character.Record.CharacterId.Should().Be(Avatar);
    }

    [Fact(DisplayName = "Friend helper sheet should offer for any attribute the first slot holding a chosen character it still has")]
    public void Test4()
    {
        Given("a friend whose Water slot holds a gone character and whose Light and Fire slots hold their second starter");
        var chosen = Sheet(new PartyBook(null, 1, supportSlots: [Slot(1, Avatar), Slot(7, SecondStarter), Slot(2, GoneCharacter), Slot(4, SecondStarter)]));

        When("I ask for a helper of any attribute");
        var fromChosen = chosen.SupporterFor(FriendHelperSheet.AnyAttribute, _masterDataProviderMock.Object);

        Then("I expect the second starter from the Fire slot, for any attribute");
        fromChosen.Attribute.Should().Be(FriendHelperSheet.AnyAttribute);
        fromChosen.Character.Record.CharacterId.Should().Be(SecondStarter);
    }

    [Fact(DisplayName = "Friend helper sheet should offer for any attribute the avatar when no character is chosen")]
    public void Test5()
    {
        Given("a friend with only the starter slots");
        var starter = Sheet(PartyBook.Starter);

        When("I ask for a helper of any attribute");
        var fromStarter = starter.SupporterFor(FriendHelperSheet.AnyAttribute, _masterDataProviderMock.Object);

        Then("I expect the avatar from the starter slots, for any attribute");
        fromStarter.Attribute.Should().Be(FriendHelperSheet.AnyAttribute);
        fromStarter.Character.Record.CharacterId.Should().Be(Avatar);
    }

    [Fact(DisplayName = "Friend helper sheet should send the helper with the memory gem and equipment it wears, and none another character wears")]
    public void Test6()
    {
        Given("a friend whose Fire helper wears a gem and a helm, while the avatar wears another helm");
        var sheet = Sheet(
            new PartyBook(null, 1, supportSlots: [Slot(4, SecondStarter)]),
            new Armory([Equipment("e00000001", SecondStarter), Equipment("e00000002", Avatar)], 2),
            new MemoryGemCase([new MemoryGemRecord("m00000001", 61, 0, 1, 0, SecondStarter, false, Defaults.RegisteredAt)], 1));

        When("I ask for its Fire helper");
        var fire = sheet.SupporterFor(4, _masterDataProviderMock.Object);

        Then("I expect the gem and the helm it wears");
        fire.Character.EquipmentIds.Should().Equal("e00000001");
        fire.Equipments.Select(equipment => equipment.EquipmentId).Should().Equal("e00000001");
        fire.MemoryGem!.MemoryGemId.Should().Be("m00000001");
        sheet.Number.Should().Be(AccountNumber.From(Defaults.AccountNumber));
        sheet.UserId.Value.Should().Be(1_000_000 + Defaults.AccountNumber);
    }

    [Fact(DisplayName = "Friend helper sheet should send the helper's power worked out from the game's stats")]
    public void Test7()
    {
        Given("a friend whose Fire slot holds their second starter, and game data giving every character 1,200 HP weighted at 4,000 in 10,000");
        var sheet = Sheet(new PartyBook(null, 1, supportSlots: [Slot(4, SecondStarter)]));
        var stats = new CombatStats(1200, 0, 0, 0, 0, 0, 0);
        _masterDataProviderMock.Setup(master => master.GetCharacter(It.IsAny<long>())).Returns(new CharacterMasterInfo(1, 5, 10) { MasterCharacterStatusId = 2 });
        _masterDataProviderMock.Setup(master => master.FindCharacterStatus(2)).Returns(new CharacterStatusMasterInfo(2, stats, stats, stats));
        _masterDataProviderMock.Setup(master => master.DefineValueOf(Defines.PartyHpCoefficient)).Returns(4000);

        When("I ask for its Fire helper");
        var fire = sheet.SupporterFor(4, _masterDataProviderMock.Object);

        Then("I expect a power of 480");
        fire.Power.Should().Be(480);
    }

    #region Helpers

    private static FriendHelperSheet Sheet(PartyBook partyBook, Armory? armory = null, MemoryGemCase? memoryGemCase = null) => new(
        AccountNumber.From(Defaults.AccountNumber),
        PlayerProfile.Unnamed,
        UserRank.Starting,
        GameRegion.Americas,
        Defaults.RegisteredAt,
        StaminaBars.Full,
        partyBook,
        Roster.Empty,
        armory ?? Armory.Empty,
        memoryGemCase ?? MemoryGemCase.Empty);

    private static SupportPartySlot Slot(int attribute, string characterId) => new(attribute, characterId, 0);

    private static EquipmentRecord Equipment(string equipmentId, string characterId) =>
        new(equipmentId, 3101000011, 1, 1, 0, 0, [], characterId, false, Defaults.RegisteredAt);

    #endregion
}
