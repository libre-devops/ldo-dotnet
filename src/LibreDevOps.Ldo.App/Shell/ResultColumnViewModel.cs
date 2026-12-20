using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A column of results: its name, how wide it is drawn, and whether the rows are sorted by it.</summary>
public sealed partial class ResultColumnViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    /// <summary>Makes the column.</summary>
    /// <param name="index">Where it is, counting from 0.</param>
    /// <param name="name">Its name.</param>
    /// <param name="width">How wide it is drawn, in pixels.</param>
    public ResultColumnViewModel(int index, string name, double width) => (Index, Name, Width) = (index, name, width);

    /// <summary>Where it is, counting from 0.</summary>
    public int Index { get; }

    /// <summary>Its name.</summary>
    public string Name { get; }

    /// <summary>How wide it is drawn, in pixels.</summary>
    public double Width { get; }

    /// <summary>Which way the rows are sorted by it.</summary>
    [ObservableProperty]
    public partial SortWay Sort { get; set; }
}
