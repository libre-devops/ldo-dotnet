using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace LibreDevOps.Ldo.Desktop.Tests.Harness;

/// <summary>
/// What a screen reader is told about a view, as drawn: a line of a list says what it is, not the
/// name of the type behind it, a control has a name, and a button or tick on one line does not
/// sound the same as the one on the next, so a person who cannot see the lines can tell which they
/// are on.
/// </summary>
internal static partial class Spoken
{
    private static readonly AutomationControlType[] Pressed =
        [AutomationControlType.Button, AutomationControlType.CheckBox, AutomationControlType.RadioButton, AutomationControlType.Hyperlink];

    // What a person moves to and uses, as the UI tests' check of the real window counts them.
    private static readonly AutomationControlType[] Used =
    [
        AutomationControlType.Button, AutomationControlType.Edit, AutomationControlType.CheckBox, AutomationControlType.RadioButton,
        AutomationControlType.ComboBox, AutomationControlType.Hyperlink, AutomationControlType.MenuItem, AutomationControlType.TabItem,
        AutomationControlType.Slider, AutomationControlType.SplitButton,
    ];

    private static readonly AutomationControlType[] Lists =
        [AutomationControlType.List, AutomationControlType.DataGrid, AutomationControlType.Tree];

    /// <summary>Fails if anything in the view would be read out as a type's name, a control shown has no name, or two lines of a list share a control's name.</summary>
    /// <param name="view">The view, measured and arranged.</param>
    /// <param name="name">The picture's name, to say where.</param>
    public static void Check(FrameworkElement view, string name)
    {
        List<string> wrong = [];
        if (UIElementAutomationPeer.CreatePeerForElement(view) is { } root)
        {
            Walk(root, null, wrong);
        }

        Assert.IsEmpty(wrong, $"In {name}, a screen reader would say:{Environment.NewLine}{string.Join(Environment.NewLine, wrong.Distinct())}");
    }

    private static void Walk(AutomationPeer peer, AutomationPeer? parent, List<string> wrong)
    {
        string said = peer.GetName();
        AutomationControlType kind = peer.GetAutomationControlType();
        if (TypeName().IsMatch(said) || RecordText().IsMatch(said))
        {
            wrong.Add($"{kind} '{said}': a type's name, not what it is");
        }

        // A scroll bar's own buttons are left to Windows, as the UI tests leave them.
        if (string.IsNullOrWhiteSpace(said) && Used.Contains(kind) && Shown(peer) && parent?.GetAutomationControlType() != AutomationControlType.ScrollBar)
        {
            wrong.Add($"{kind} #{peer.GetAutomationId()} ({peer.GetClassName()}) {Where(peer)}, tip '{peer.GetHelpText()}': no name");
        }

        List<AutomationPeer> children = peer.GetChildren() ?? [];
        if (Lists.Contains(kind) && children.Count > 1)
        {
            SameOnTwoLines(children, wrong);
        }

        foreach (AutomationPeer child in children)
        {
            Walk(child, peer, wrong);
        }
    }

    // Whether a person would see it: a view drawn off screen counts as off screen to Windows, so
    // this asks whether it and everything round it are set to be seen.
    private static bool Shown(AutomationPeer peer)
    {
        if (peer is not UIElementAutomationPeer { Owner: { } owner })
        {
            return false;
        }

        for (DependencyObject? element = owner; element is not null; element = VisualTreeHelper.GetParent(element))
        {
            if (element is UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    // Where a control is: the nearest named element round it, and what it shows.
    private static string Where(AutomationPeer peer)
    {
        if (peer is not UIElementAutomationPeer { Owner: FrameworkElement owner })
        {
            return string.Empty;
        }

        string near = string.Empty;
        for (DependencyObject? element = owner; element is not null; element = VisualTreeHelper.GetParent(element))
        {
            if (element is FrameworkElement { Name.Length: > 0 } named)
            {
                near = $"{named.GetType().Name} '{named.Name}'";
                break;
            }
        }

        return $"in {near}, showing {owner.DataContext?.GetType().Name}";
    }

    // A control's name on more than one line of the same list.
    private static void SameOnTwoLines(List<AutomationPeer> lines, List<string> wrong)
    {
        Dictionary<string, int> lineCounts = [];
        foreach (AutomationPeer line in lines)
        {
            HashSet<string> names = [];
            Collect(line, names);
            foreach (string name in names)
            {
                lineCounts[name] = lineCounts.GetValueOrDefault(name) + 1;
            }
        }

        wrong.AddRange(lineCounts.Where(pair => pair.Value > 1).Select(pair => $"'{pair.Key}' on {pair.Value} lines of one list"));
    }

    private static void Collect(AutomationPeer peer, HashSet<string> names)
    {
        foreach (AutomationPeer child in peer.GetChildren() ?? [])
        {
            if (Pressed.Contains(child.GetAutomationControlType()) && child.GetName() is { Length: > 0 } name)
            {
                _ = names.Add(name);
            }

            Collect(child, names);
        }
    }

    [GeneratedRegex(@"^(LibreDevOps|System|MS|CommunityToolkit)\.[\w.`+]+$", RegexOptions.CultureInvariant)]
    private static partial Regex TypeName();

    // What a record says of itself when nothing better is given: "Shortcut { Keys = ... }".
    [GeneratedRegex(@"^[A-Z]\w* \{ \w+ = ", RegexOptions.CultureInvariant)]
    private static partial Regex RecordText();
}
