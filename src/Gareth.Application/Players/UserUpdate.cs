using Gareth.Domain.Players;

namespace Gareth.Application.Players;

public sealed record UserUpdate(
    string? Name,
    string? Comment,
    Gender? Gender,
    long? FavoriteMasterCharacterId);
