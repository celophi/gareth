using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Users;

public sealed record UserExtendsResponseViewModel(int Code, UserStatusStructViewModel UserStatus, GemStructViewModel Gem);
