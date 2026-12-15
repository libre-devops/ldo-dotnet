using System.Reflection;

namespace LibreDevOps.Ldo.Architecture.Tests.Layering;

/// <summary>Where the repository is, as the build recorded it.</summary>
internal static class RepositoryRoot
{
    public static string Find()
    {
        foreach (AssemblyMetadataAttribute attribute in typeof(RepositoryRoot).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (attribute.Key == "RepositoryRoot" && attribute.Value is not null)
            {
                return attribute.Value;
            }
        }

        throw new InvalidOperationException("The build did not record where the repository is.");
    }
}
