using Gareth.Domain.Friends;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Friends;

public class FriendListTests
{
    private static readonly AccountNumber Me = AccountNumber.From(1);
    private static readonly AccountNumber Friend = AccountNumber.From(2);
    private static readonly AccountNumber Applicant = AccountNumber.From(3);
    private static readonly AccountNumber Applied = AccountNumber.From(4);
    private static readonly AccountNumber Stranger = AccountNumber.From(5);

    private static readonly FriendLimits Roomy = new(10);

    [Fact(DisplayName = "Friend list should sort a player's friendships into friends, applications received and applications sent")]
    public void Test1()
    {
        When("I load my friendships, with one between two other players among them");
        var list = MyList();

        Then("I expect each in its place, and the stray one left out");
        list.Friends.Select(friendship => friendship.Id).Should().Equal("friend");
        list.Received.Select(friendship => friendship.Id).Should().Equal("received");
        list.Sent.Select(friendship => friendship.Id).Should().Equal("sent");
        list.FriendNumbers.Should().Equal(Friend);
        list.Knows(Me).Should().BeTrue();
        list.Knows(Applicant).Should().BeTrue();
        list.Knows(Stranger).Should().BeFalse();
    }

    [Fact(DisplayName = "Friend list should apply to a stranger with a waiting application")]
    public void Test2()
    {
        Given("my friend list");
        var list = MyList();

        When("I apply to the stranger");
        var friendship = list.Apply(new FriendList(Stranger, []), Roomy, Roomy, "new", Defaults.UtcNow);

        Then("I expect a waiting application from me, which my list now counts as sent");
        friendship.Should().Be(new Friendship("new", Me, Stranger, Defaults.UtcNow, null));
        friendship.IsPending.Should().BeTrue();
        list.Sent.Should().Contain(friendship);
    }

    [Fact(DisplayName = "Friend list should refuse an application to the player themselves")]
    public void Test3()
    {
        When("I apply to myself");
        var apply = () => MyList().Apply(new FriendList(Me, []), Roomy, Roomy, "new", Defaults.UtcNow);

        Then("I expect the player not found refusal");
        apply.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.FriendPlayerNotFound);
    }

    [Theory(DisplayName = "Friend list should refuse an application when ")]
    [InlineData("I already know the player", 2, 10, 10, GameErrorType.FriendApplicationDuplicated)]
    [InlineData("my friend list is full", 5, 1, 10, GameErrorType.FriendListFull)]
    public void Test4(string _, long target, int ownLimit, int targetLimit, GameErrorType expected)
    {
        When("I apply under those limits");
        var apply = () => MyList().Apply(
            new FriendList(AccountNumber.From(target), []), new FriendLimits(ownLimit), new FriendLimits(targetLimit), "new", Defaults.UtcNow);

        Then("I expect the matching refusal");
        apply.Should().Throw<GameException>().Which.ErrorType.Should().Be(expected);
    }

    [Fact(DisplayName = "Friend list should allow as many applications sent as the player's rank allows friends")]
    public void Test5()
    {
        Given("a rank that allows one friend, no friends yet, and one application sent");
        var list = new FriendList(Me, [Friendship.Apply("sent", Me, Applied, Defaults.UtcNow)]);

        When("I apply to the stranger");
        var apply = () => list.Apply(new FriendList(Stranger, []), new FriendLimits(1), Roomy, "new", Defaults.UtcNow);

        Then("I expect my applications to be full");
        apply.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.FriendApplicationsFull);
    }

    [Theory(DisplayName = "Friend list should refuse an application to a player with room for one when ")]
    [InlineData("they have an application waiting", false, GameErrorType.FriendTargetApplicationsFull)]
    [InlineData("they have a friend, even with an application waiting too", true, GameErrorType.FriendTargetListFull)]
    public void Test6(string _, bool hasFriend, GameErrorType expected)
    {
        Given("a stranger whose rank allows one friend, with an application waiting and maybe a friend");
        var waiting = Friendship.Apply("waiting", Applicant, Stranger, Defaults.UtcNow);
        var friend = Friendship.Apply("theirs", Stranger, Friend, Defaults.UtcNow).Approve(Defaults.UtcNow);
        var stranger = new FriendList(Stranger, hasFriend ? [waiting, friend] : [waiting]);

        When("I apply to the stranger");
        var apply = () => MyList().Apply(stranger, Roomy, new FriendLimits(1), "new", Defaults.UtcNow);

        Then("I expect the refusal for what is full, the friend list first");
        apply.Should().Throw<GameException>().Which.ErrorType.Should().Be(expected);
    }

    [Fact(DisplayName = "Friend list should name the player who sent a received application")]
    public void Test7()
    {
        Given("my friend list");
        var list = MyList();

        When("I ask who sent the application I received");
        var applicant = list.ApplicantOf("received");

        Then("I expect the applicant");
        applicant.Should().Be(Applicant);
    }

    [Fact(DisplayName = "Friend list should approve a received application into a friendship")]
    public void Test8()
    {
        Given("my friend list");
        var list = MyList();

        When("I approve the application I received");
        var approved = list.Approve("received", new FriendList(Applicant, []), Roomy, Roomy, Defaults.UtcNow);

        Then("I expect it approved now, and counted among my friends");
        approved.ApprovedAt.Should().Be(Defaults.UtcNow);
        list.FriendNumbers.Should().BeEquivalentTo([Friend, Applicant]);
        list.Received.Should().BeEmpty();
    }

    [Theory(DisplayName = "Friend list should refuse to approve when ")]
    [InlineData("the id is my own application", "sent", 10, 10, GameErrorType.FriendApplicationNotFound)]
    [InlineData("my friend list is full", "received", 1, 10, GameErrorType.FriendListFull)]
    [InlineData("the applicant's friend list is full", "received", 10, 0, GameErrorType.FriendTargetListFull)]
    public void Test9(string _, string applicationId, int ownFriends, int applicantFriends, GameErrorType expected)
    {
        When("I approve under those limits");
        var approve = () => MyList().Approve(
            applicationId, new FriendList(Applicant, []), new FriendLimits(ownFriends), new FriendLimits(applicantFriends), Defaults.UtcNow);

        Then("I expect the matching refusal");
        approve.Should().Throw<GameException>().Which.ErrorType.Should().Be(expected);
    }

    [Fact(DisplayName = "Friend list should deny a received application and return it for deleting")]
    public void Test10()
    {
        Given("my friend list");
        var list = MyList();

        When("I deny the application I received");
        var denied = list.Deny("received");

        Then("I expect it returned for deleting, and the applicant no longer known");
        denied.Id.Should().Be("received");
        list.Knows(Applicant).Should().BeFalse();
    }

    [Fact(DisplayName = "Friend list should withdraw a sent application and return it for deleting")]
    public void Test11()
    {
        Given("my friend list");
        var list = MyList();

        When("I withdraw the application I sent");
        var withdrawn = list.Cancel("sent");

        Then("I expect it returned for deleting, and the player I applied to no longer known");
        withdrawn.Id.Should().Be("sent");
        list.Knows(Applied).Should().BeFalse();
    }

    [Fact(DisplayName = "Friend list should end a friendship and return it for deleting")]
    public void Test12()
    {
        Given("my friend list");
        var list = MyList();

        When("I end my friendship");
        var ended = list.Unfriend(Friend);

        Then("I expect it returned for deleting, and the friend no longer known");
        ended.Id.Should().Be("friend");
        list.Knows(Friend).Should().BeFalse();
    }

    [Fact(DisplayName = "Friend list should refuse to deny a sent application, withdraw a received one, or end a friendship it does not have")]
    public void Test13()
    {
        When("I try each the wrong way round");
        var list = MyList();

        Then("I expect each refused");
        list.Invoking(own => own.Deny("sent")).Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.FriendApplicationNotFound);
        list.Invoking(own => own.Cancel("received")).Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.FriendApplicationNotFound);
        list.Invoking(own => own.Unfriend(Applied)).Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.FriendPlayerNotFound);
    }

    #region Helpers

    private static FriendList MyList() => new(
        Me,
        [
            new Friendship("friend", Me, Friend, Defaults.RegisteredAt, Defaults.RegisteredAt),
            new Friendship("received", Applicant, Me, Defaults.RegisteredAt, null),
            new Friendship("sent", Me, Applied, Defaults.RegisteredAt, null),
            new Friendship("stray", Friend, Stranger, Defaults.RegisteredAt, null),
        ]);

    #endregion
}
