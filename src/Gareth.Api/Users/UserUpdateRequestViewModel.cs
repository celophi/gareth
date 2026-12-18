using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Users;

public sealed record UserUpdateRequestViewModel(
    string? Name,
    string? Comment,
    int? Gender,
    int? Language,
    long? FavoriteMasterCharacterId,
    string? Hdr);
