using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed record UserUpdate(
    string? Name,
    string? Comment,
    Gender? Gender,
    long? FavoriteMasterCharacterId);
