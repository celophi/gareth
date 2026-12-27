using Microsoft.Extensions.Options;

namespace Gareth.Infrastructure.Providers.Cdn;

[OptionsValidator]
public sealed partial class CdnOptionsValidator : IValidateOptions<CdnOptions>
{
}
