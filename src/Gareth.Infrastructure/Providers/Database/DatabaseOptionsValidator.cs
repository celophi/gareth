using Microsoft.Extensions.Options;

namespace Gareth.Infrastructure.Providers.Database;

[OptionsValidator]
public sealed partial class DatabaseOptionsValidator : IValidateOptions<DatabaseOptions>
{
}
