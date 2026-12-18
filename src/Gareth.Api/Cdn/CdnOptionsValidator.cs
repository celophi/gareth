using Microsoft.Extensions.Options;

namespace Gareth.Api.Cdn;

[OptionsValidator]
public sealed partial class CdnOptionsValidator : IValidateOptions<CdnOptions>
{
}
