using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.App.Tests;

/// <summary>
/// Reads every line a view model lists, as a screen reader reads a line: by what it says of
/// itself, and the words it gives its controls. None may be only the name of the type behind it,
/// which is what a line says when it says nothing better.
/// </summary>
internal static partial class SpokenLines
{
    /// <summary>Fails if any line the view model lists, or lists inside one of its parts, would be read out as a type's name.</summary>
    /// <param name="model">A view model, filled.</param>
    public static void AssertEachSaysWhatItIs(object model)
    {
        List<string> wrong = [];
        int lines = 0;
        Walk(model, 0, wrong, ref lines, new HashSet<object>(ReferenceEqualityComparer.Instance));
        Assert.IsGreaterThan(0, lines, "It listed nothing, so nothing was heard.");
        Assert.IsEmpty(wrong, $"Read out as a type's name:{Environment.NewLine}{string.Join(Environment.NewLine, wrong.Distinct())}");
    }

    private static void Walk(object model, int depth, List<string> wrong, ref int lines, HashSet<object> seen)
    {
        // A runbook's settings are what it is made from, not lines on the screen.
        if (depth > 3 || model.GetType().Name.EndsWith("Settings", StringComparison.Ordinal) || !seen.Add(model))
        {
            return;
        }

        foreach (PropertyInfo property in Readable(model.GetType()))
        {
            object? value = property.GetValue(model);
            if (value is IEnumerable items and not string)
            {
                foreach (object? item in items)
                {
                    if (item is null || !Ours(item.GetType()))
                    {
                        continue;
                    }

                    lines++;
                    string said = item.ToString() ?? string.Empty;
                    if (said == item.GetType().FullName || RecordText().IsMatch(said))
                    {
                        wrong.Add($"{item.GetType().Name} in {model.GetType().Name}.{property.Name}: '{said}'");
                    }

                    // The words its tick and buttons are given, which a screen reader reads too.
                    foreach (PropertyInfo words in Readable(item.GetType()).Where(each => each.PropertyType == typeof(string)))
                    {
                        _ = words.GetValue(item);
                    }

                    Walk(item, depth + 1, wrong, ref lines, seen);
                }
            }
            else if (value is not null && Ours(value.GetType()))
            {
                Walk(value, depth + 1, wrong, ref lines, seen);
            }
        }
    }

    private static IEnumerable<PropertyInfo> Readable(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.CanRead && property.GetIndexParameters().Length == 0);

    private static bool Ours(Type type) =>
        !type.IsValueType && type.Namespace is { } name && name.StartsWith("LibreDevOps.Ldo.App", StringComparison.Ordinal);

    // What a record says of itself when nothing better is given: "Shortcut { Keys = ... }".
    [GeneratedRegex(@"^[A-Z]\w* \{ \w+ = ", RegexOptions.CultureInvariant)]
    private static partial Regex RecordText();
}
