using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record WeaponLevelStructViewModel(int WeaponType, int Exp, int Level);
