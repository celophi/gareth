using Microsoft.Extensions.Options;

namespace Gareth.Api.Maintenance;

[OptionsValidator]
public sealed partial class MaintenanceOptionsValidator : IValidateOptions<MaintenanceOptions>
{
}
