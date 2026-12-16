using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>A font to choose: one on this computer, or the app's own.</summary>
/// <param name="Family">The font's family name, or null for the app's own.</param>
/// <param name="Name">What the list shows.</param>
public sealed record FontOption(string? Family, string Name);

/// <summary>
/// The fonts words and code are set in, and how large words are drawn: as Windows' own text size
/// (which WPF leaves to each app) unless a size is chosen. Kept for next time.
/// </summary>
public sealed partial class TextViewModel : ObservableObject
{
    /// <summary>The smallest text size, in percent.</summary>
    public const int Smallest = 90;

    /// <summary>The largest text size, in percent. Windows' own goes to 225, and is held to this.</summary>
    public const int Largest = 200;

    private const int Step = 10;

    // Fonts made for reading on a screen, and fixed-width ones, that come with Windows: first in
    // their lists after the app's own, each where this computer has it.
    private static readonly string[] Readable = ["Segoe UI", "Verdana", "Sitka Text", "Calibri", "Tahoma", "Arial"];
    private static readonly string[] Fixed = ["Cascadia Code", "Consolas", "Lucida Console", "Courier New"];

    private readonly Action<string?, string?, int?> keep;
    private readonly Lazy<IReadOnlyCollection<string>> installed;
    private readonly FontOption appText = new(null, AppTexts.SettingsFontApp.Format(new TextValue("font", "Segoe UI Variable")));
    private readonly FontOption appCode = new(null, AppTexts.SettingsFontApp.Format(new TextValue("font", "Cascadia Mono")));
    private FontOption textFont;
    private FontOption codeFont;
    private int? chosenSize;

    /// <summary>Starts with the fonts and the size kept.</summary>
    /// <param name="installed">
    /// The fonts on this computer, by family name: asked for only when a list of them is first
    /// shown, as reading them takes a moment the app's start should not.
    /// </param>
    /// <param name="textFont">The words' font kept, or null for the app's.</param>
    /// <param name="codeFont">The code's font kept, or null for the app's.</param>
    /// <param name="size">The text size kept, in percent, or null to follow Windows.</param>
    /// <param name="keep">Keeps a change; nothing when null.</param>
    public TextViewModel(Func<IReadOnlyCollection<string>> installed, string? textFont = null, string? codeFont = null, int? size = null, Action<string?, string?, int?>? keep = null)
    {
        ArgumentNullException.ThrowIfNull(installed);
        this.installed = new(installed);
        this.keep = keep ?? ((_, _, _) => { });
        this.textFont = textFont is null ? appText : new FontOption(textFont, textFont);
        this.codeFont = codeFont is null ? appCode : new FontOption(codeFont, codeFont);
        chosenSize = size is int kept ? Math.Clamp(kept, Smallest, Largest) : null;
    }

    /// <summary>The sizes, in points at 100%, the views set words in: each is drawn at the text size.</summary>
    public static IReadOnlyList<double> Sizes { get; } = [11, 12, 12.5, 13, 14, 15, 16, 17, 18, 20, 24, 32];

    /// <summary>The heights, at 100%, that hold a set number of lines: each grows with the text size.</summary>
    public static IReadOnlyList<int> Heights { get; } = [34];

    /// <summary>
    /// The widths, at 100%, of the views' columns and panes that hold words: each grows with the
    /// text size, so larger words reflow rather than being cut off.
    /// </summary>
    public static IReadOnlyList<int> Widths { get; } = [52, 64, 66, 76, 84, 86, 90, 92, 96, 100, 104, 108, 110, 112, 118, 120, 122, 128, 140, 150, 160, 164, 176, 190, 200, 208, 216, 220, 230, 240, 260, 280, 300, 310, 320, 330, 340, 350, 360, 370, 380, 460, 560, 640];

    /// <summary>The words' fonts to choose from: the app's, then those made for reading, then the rest.</summary>
    public IReadOnlyList<FontOption> TextFonts => field ??= Listed(appText, Readable, ref textFont, nameof(TextFont));

    /// <summary>The code's fonts to choose from: the app's, then fixed-width ones, then the rest.</summary>
    public IReadOnlyList<FontOption> CodeFonts => field ??= Listed(appCode, Fixed, ref codeFont, nameof(CodeFont));

    /// <summary>The words' font.</summary>
    public FontOption TextFont
    {
        get => textFont;
        set
        {
            if (value is not null && SetProperty(ref textFont, value))
            {
                Keep();
            }
        }
    }

    /// <summary>The code's font.</summary>
    public FontOption CodeFont
    {
        get => codeFont;
        set
        {
            if (value is not null && SetProperty(ref codeFont, value))
            {
                Keep();
            }
        }
    }

    /// <summary>Windows' own text size, in percent, told by the window: 100 until it is.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Size), nameof(SizeText), nameof(WindowsText))]
    [NotifyCanExecuteChangedFor(nameof(LargerCommand), nameof(SmallerCommand))]
    public partial int WindowsSize { get; set; } = 100;

    /// <summary>The text size words are drawn at, in percent.</summary>
    public int Size => Math.Clamp(chosenSize ?? WindowsSize, Smallest, Largest);

    /// <summary>The text size, as a percentage.</summary>
    public string SizeText => AppTexts.SettingsZoomLevel.Format(new TextValue("percent", Size.ToString(CultureInfo.InvariantCulture)));

    /// <summary>Whether the size follows Windows'.</summary>
    public bool FollowsWindows => chosenSize is null;

    /// <summary>What following Windows' text size would give.</summary>
    public string WindowsText => AppTexts.SettingsTextSizeWindows.Format(new TextValue("percent", Math.Clamp(WindowsSize, Smallest, Largest).ToString(CultureInfo.InvariantCulture)));

    private bool CanGrow => Size < Largest;

    private bool CanShrink => Size > Smallest;

    [RelayCommand(CanExecute = nameof(CanGrow))]
    private void Larger() => Choose(((Size / Step) + 1) * Step);

    [RelayCommand(CanExecute = nameof(CanShrink))]
    private void Smaller() => Choose((((Size + Step - 1) / Step) - 1) * Step);

    [RelayCommand(CanExecute = nameof(FollowsWindowsNot))]
    private void AsWindows() => Choose(null);

    private bool FollowsWindowsNot => !FollowsWindows;

    private void Choose(int? size)
    {
        int? held = size is int wanted ? Math.Clamp(wanted, Smallest, Largest) : null;
        if (held == chosenSize)
        {
            return;
        }

        chosenSize = held;
        OnPropertyChanged(nameof(Size));
        OnPropertyChanged(nameof(SizeText));
        OnPropertyChanged(nameof(FollowsWindows));
        LargerCommand.NotifyCanExecuteChanged();
        SmallerCommand.NotifyCanExecuteChanged();
        AsWindowsCommand.NotifyCanExecuteChanged();
        Keep();
    }

    private void Keep() => keep(textFont.Family, codeFont.Family, chosenSize);

    // The list, built once. A font kept that this computer no longer has becomes the app's own
    // (drawn so already: Windows sets missing fonts in its own).
    private List<FontOption> Listed(FontOption own, IEnumerable<string> first, ref FontOption chosen, string name)
    {
        List<FontOption> options = Options(own, first, installed.Value);
        if (!options.Contains(chosen))
        {
            chosen = own;
            OnPropertyChanged(name);
        }

        return options;
    }

    private static List<FontOption> Options(FontOption own, IEnumerable<string> first, IReadOnlyCollection<string> installed)
    {
        HashSet<string> on = new(installed, StringComparer.OrdinalIgnoreCase);
        List<FontOption> options = [own];
        List<string> named = [.. first.Where(on.Contains)];
        options.AddRange(named.Select(family => new FontOption(family, family)));
        HashSet<string> taken = new(named, StringComparer.OrdinalIgnoreCase);
        options.AddRange(on.Where(family => !taken.Contains(family)).Order(StringComparer.OrdinalIgnoreCase).Select(family => new FontOption(family, family)));
        return options;
    }
}
