using System.Reflection;

namespace LibreDevOps.Ldo.Core.Words;

/// <summary>Every piece of text the app can show, found by id.</summary>
/// <remarks>
/// Each assembly keeps its own sentences in a static class of <see cref="TextEntry"/> fields, and the
/// app loads those classes when it starts. So a sentence is written once, and a test can read them all.
/// </remarks>
public static class TextCatalogue
{
    private static readonly Lock Gate = new();
    private static readonly Dictionary<string, TextEntry> Entries = new(StringComparer.Ordinal);
    private static readonly HashSet<Type> Loaded = [];

    /// <summary>Every entry loaded so far.</summary>
    public static IReadOnlyCollection<TextEntry> All
    {
        get
        {
            lock (Gate)
            {
                return [.. Entries.Values];
            }
        }
    }

    /// <summary>Reads the public static <see cref="TextEntry"/> fields of each class. Loading a class twice does nothing.</summary>
    /// <param name="textClasses">The classes that hold text.</param>
    /// <exception cref="InvalidOperationException">Two entries have the same id.</exception>
    public static void Load(params ReadOnlySpan<Type> textClasses)
    {
        lock (Gate)
        {
            foreach (Type textClass in textClasses)
            {
                if (Loaded.Add(textClass))
                {
                    LoadFields(textClass);
                }
            }
        }
    }

    /// <summary>Finds an entry by its id.</summary>
    /// <param name="id">The entry's id.</param>
    /// <returns>The entry.</returns>
    /// <exception cref="KeyNotFoundException">No loaded entry has that id.</exception>
    public static TextEntry Find(string id)
    {
        lock (Gate)
        {
            if (Entries.TryGetValue(id, out TextEntry? entry))
            {
                return entry;
            }
        }

        throw new KeyNotFoundException($"No text has the id '{id}'.");
    }

    private static void LoadFields(Type textClass)
    {
        foreach (FieldInfo field in textClass.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.GetValue(null) is TextEntry entry && !Entries.TryAdd(entry.Id, entry))
            {
                throw new InvalidOperationException($"Two texts have the id '{entry.Id}'.");
            }
        }
    }
}
