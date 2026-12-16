using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Checks an Azure scope before it goes into a path: a reply is not to be trusted with one.</summary>
internal static class AzureScopes
{
    private static readonly char[] Refused = ['/', '?', '#', '%', '\\'];

    /// <summary>Gives the scope with one leading slash and none at the end, its case kept.</summary>
    /// <exception cref="InputException">It is not a subscription, something under one, or a management group.</exception>
    public static string Check(string scope)
    {
        string[] parts = scope.Trim().Trim('/').Split('/');
        bool plain = parts.All(part => part.Length > 0 && part != "." && part != ".." && part.IndexOfAny(Refused) < 0 && !part.Any(char.IsWhiteSpace));
        bool subscription = parts.Length >= 2 && Is(parts[0], "subscriptions") && Guids.IsGuid(parts[1]);
        bool managementGroup = parts.Length == 4 && Is(parts[0], "providers") && Is(parts[1], "Microsoft.Management") && Is(parts[2], "managementGroups");
        return plain && (subscription || managementGroup)
            ? "/" + string.Join('/', parts)
            : throw new InputException(CloudTexts.PimScopeBad.With(new TextValue("value", scope)), CloudTexts.PimScopeBadHint.With());
    }

    private static bool Is(string part, string name) => string.Equals(part, name, StringComparison.OrdinalIgnoreCase);
}
