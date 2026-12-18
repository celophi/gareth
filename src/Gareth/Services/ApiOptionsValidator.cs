using Microsoft.Extensions.Options;

namespace Gareth.Services;

[OptionsValidator]
public sealed partial class ApiOptionsValidator : IValidateOptions<ApiOptions>
{
}
