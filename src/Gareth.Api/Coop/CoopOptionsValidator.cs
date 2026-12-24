using Microsoft.Extensions.Options;

namespace Gareth.Api.Coop;

[OptionsValidator]
public sealed partial class CoopOptionsValidator : IValidateOptions<CoopOptions>
{
}
