using Microsoft.Extensions.Options;

namespace Gareth.Api.Protocol;

[OptionsValidator]
public sealed partial class GameProtocolOptionsValidator : IValidateOptions<GameProtocolOptions>
{
}
