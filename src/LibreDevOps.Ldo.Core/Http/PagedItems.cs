using System.Text.Json;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>Every item of a list that came in pages.</summary>
/// <param name="Items">The items, in the order the service gave them. Only JSON objects are kept.</param>
/// <param name="Pages">How many pages were read.</param>
public sealed record PagedItems(IReadOnlyList<JsonElement> Items, int Pages);
