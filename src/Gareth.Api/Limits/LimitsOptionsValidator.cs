using Microsoft.Extensions.Options;

namespace Gareth.Api.Limits;

public sealed class LimitsOptionsValidator : IValidateOptions<LimitsOptions>
{
    public ValidateOptionsResult Validate(string? name, LimitsOptions options)
    {
        var below = new[]
            {
                (Name: nameof(LimitsOptions.NewAccountsPerHour), Value: options.NewAccountsPerHour),
                (Name: nameof(LimitsOptions.RequestsPerMinute), Value: options.RequestsPerMinute),
                (Name: nameof(LimitsOptions.AssetMegabytesPerDay), Value: options.AssetMegabytesPerDay),
            }
            .Where(setting => setting.Value < 0)
            .Select(setting => $"Set {LimitsOptions.Section}:{setting.Name} to 0 or more, not {setting.Value}. 0 turns the limit off.")
            .ToList();

        return below.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(below);
    }
}
