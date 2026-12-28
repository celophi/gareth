namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestUserUpdateRequestViewModel
{
    public string? Name { get; set; }

    public string? Comment { get; set; }

    public int? Gender { get; set; }

    public int? Language { get; set; }

    public long? FavoriteMasterCharacterId { get; set; }

    public string? Hdr { get; set; }
}
