using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>One of a few ways the app can look, as a radio button shows it: chosen or not.</summary>
/// <typeparam name="T">What is chosen.</typeparam>
public sealed class LookOption<T> : ObservableObject
    where T : struct, Enum
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    private readonly Func<T> chosen;
    private readonly Action<T> choose;

    /// <summary>Makes an option.</summary>
    /// <param name="value">What it chooses.</param>
    /// <param name="name">Its name, as shown.</param>
    /// <param name="chosen">What is chosen now.</param>
    /// <param name="choose">Chooses it.</param>
    /// <param name="about">A line on it, or none.</param>
    public LookOption(T value, string name, Func<T> chosen, Action<T> choose, string about = "")
    {
        Value = value;
        Name = name;
        About = about;
        this.chosen = chosen ?? throw new ArgumentNullException(nameof(chosen));
        this.choose = choose ?? throw new ArgumentNullException(nameof(choose));
    }

    /// <summary>What it chooses.</summary>
    public T Value { get; }

    /// <summary>Its name, as shown.</summary>
    public string Name { get; }

    /// <summary>A line on it, or empty.</summary>
    public string About { get; }

    /// <summary>Whether it is the one chosen. Setting it chooses it; clearing it does nothing.</summary>
    public bool IsChosen
    {
        get => EqualityComparer<T>.Default.Equals(chosen(), Value);
        set
        {
            if (value)
            {
                choose(Value);
            }
        }
    }

    /// <summary>Says that what is chosen may have changed.</summary>
    internal void Refresh() => OnPropertyChanged(nameof(IsChosen));
}
