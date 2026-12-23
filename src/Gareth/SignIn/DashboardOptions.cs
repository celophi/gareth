namespace Gareth.SignIn;

public sealed record DashboardOptions
{
    public const string Section = "Dashboard";

    public string Password { get; init; } = string.Empty;

    public bool RequiresSignIn => Password.Length > 0;
}
