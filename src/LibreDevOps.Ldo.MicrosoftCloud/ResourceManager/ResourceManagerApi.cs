using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.ResourceManager;

/// <summary>What makes a client for Azure Resource Manager.</summary>
public static class ResourceManagerApi
{
    /// <summary>The service's name, as a person reads it.</summary>
    public const string Name = "Azure Resource Manager";

    /// <summary>Makes the options for a Resource Manager client. It has no error codes of its own to explain.</summary>
    /// <param name="address">Resource Manager's address in the profile's cloud.</param>
    /// <param name="userAgent">What the app calls itself.</param>
    /// <returns>The options.</returns>
    public static ApiClientOptions Options(Uri address, string userAgent) => new(Name, address, userAgent, new Dictionary<string, TextEntry>(StringComparer.Ordinal), HttpLimits.Default);
}
