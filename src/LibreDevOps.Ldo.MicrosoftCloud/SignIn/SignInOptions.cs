namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>The time limits of signing in.</summary>
public sealed record SignInOptions
{
    /// <summary>The defaults.</summary>
    public static SignInOptions Default { get; } = new();

    /// <summary>The longest the Azure CLI is given to hand over a token.</summary>
    public TimeSpan CliProcessLimit { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>The longest a person is given to sign in in a browser.</summary>
    public TimeSpan InteractiveLimit { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>How long before it expires a token is replaced.</summary>
    public TimeSpan RenewBefore { get; init; } = TimeSpan.FromMinutes(5);
}
