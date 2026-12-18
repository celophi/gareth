using Microsoft.Extensions.Options;

namespace Gareth.Infrastructure.Providers.MasterData;

[OptionsValidator]
public sealed partial class MasterDataOptionsValidator : IValidateOptions<MasterDataOptions>
{
}
