using Microsoft.Extensions.Options;

namespace Gareth.Infrastructure.Providers.Signing;

[OptionsValidator]
public sealed partial class SigningOptionsValidator : IValidateOptions<SigningOptions>
{
}
