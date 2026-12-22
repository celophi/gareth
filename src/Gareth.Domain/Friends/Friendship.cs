using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Friends;

public sealed record Friendship(string Id, AccountNumber Applicant, AccountNumber Target, DateTimeOffset AppliedAt, DateTimeOffset? ApprovedAt)
{
    public bool IsPending => ApprovedAt is null;

    public bool Involves(AccountNumber number) => Applicant == number || Target == number;

    public AccountNumber OtherThan(AccountNumber number) => Applicant == number ? Target : Applicant;

    public static Friendship Apply(string id, AccountNumber applicant, AccountNumber target, DateTimeOffset now) => new(id, applicant, target, now, null);

    public Friendship Approve(DateTimeOffset now) => this with { ApprovedAt = now };
}
