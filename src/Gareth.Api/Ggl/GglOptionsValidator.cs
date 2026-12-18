using Microsoft.Extensions.Options;

namespace Gareth.Api.Ggl;

[OptionsValidator]
public sealed partial class GglOptionsValidator : IValidateOptions<GglOptions>
{
}
