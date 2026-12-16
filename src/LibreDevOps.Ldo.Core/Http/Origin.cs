using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>The rule that keeps a token at home: a request goes to the service's own scheme, host and port, or nowhere.</summary>
internal static class Origin
{
    /// <summary>Gives the address a request goes to.</summary>
    /// <param name="options">The service.</param>
    /// <param name="target">A path under the service's address, or a full address (a next page) that must be the service's own.</param>
    /// <returns>The address.</returns>
    /// <exception cref="ApiException">A full address that is not the service's own, carries a user, or cannot be read. Nothing is sent.</exception>
    public static Uri Resolve(ApiClientOptions options, string target)
    {
        // A path such as /v1.0/devices parses as a file address on Linux: a full address is told by its ://.
        if (!target.Contains("://", StringComparison.Ordinal))
        {
            return new Uri(options.BaseAddress.AbsoluteUri.TrimEnd('/') + "/" + target.TrimStart('/'));
        }

        if (!Uri.TryCreate(target, UriKind.Absolute, out Uri? address))
        {
            throw new ApiException(CoreTexts.HttpRefusedUnreadable.With(new TextValue("api", options.Name))) { Api = options.Name };
        }

        if (address.UserInfo.Length > 0 || !IsSame(address, options.BaseAddress))
        {
            throw new ApiException(CoreTexts.HttpRefusedOrigin.With(
                new TextValue("api", options.Name),
                new TextValue("scheme", address.Scheme),
                new TextValue("host", address.Host)))
            {
                Api = options.Name,
            };
        }

        return address;
    }

    /// <summary>Whether two addresses are the same place: the same scheme, host and port, and https.</summary>
    public static bool IsSame(Uri one, Uri other) =>
        one.Scheme == Uri.UriSchemeHttps
        && one.Scheme == other.Scheme
        && string.Equals(one.Host, other.Host, StringComparison.OrdinalIgnoreCase)
        && one.Port == other.Port;
}
