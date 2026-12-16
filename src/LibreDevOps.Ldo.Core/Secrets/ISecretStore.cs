namespace LibreDevOps.Ldo.Core.Secrets;

/// <summary>
/// Where a secret a person gives the app is kept, such as an API token: on Windows, the
/// person's own Credential Manager. Never the settings file, and never a log.
/// </summary>
public interface ISecretStore
{
    /// <summary>Reads a secret.</summary>
    /// <param name="name">The secret's name, such as ldo-dotnet/atlassian/work.</param>
    /// <returns>The secret, or null when none is kept.</returns>
    string? Read(string name);

    /// <summary>Keeps a secret, in place of any kept under the name.</summary>
    /// <param name="name">The secret's name.</param>
    /// <param name="account">Who the secret belongs to, shown beside it where the store is seen.</param>
    /// <param name="secret">The secret.</param>
    void Write(string name, string account, string secret);

    /// <summary>Forgets a secret. Forgetting one that is not kept does nothing.</summary>
    /// <param name="name">The secret's name.</param>
    void Delete(string name);
}
