namespace Gareth.Api.Users;

public sealed record UserUpdateRequestViewModel(
    string? Name,
    string? Comment,
    int? Gender,
    int? Language,
    long? FavoriteMasterCharacterId);
