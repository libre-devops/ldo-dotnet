namespace LibreDevOps.Ldo.App.Builder;

/// <summary>Where a step dragged over the runbook would go, from where its cards are drawn.</summary>
public static class DropPlace
{
    /// <summary>The place before the first card whose middle is below the mouse, or the end.</summary>
    /// <param name="middles">Each card's middle, top to bottom.</param>
    /// <param name="down">How far down the mouse is.</param>
    /// <returns>The place.</returns>
    public static int Index(IEnumerable<double> middles, double down) => (middles ?? []).Count(middle => middle < down);
}
