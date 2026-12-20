using System.Windows;
using System.Windows.Threading;
using LibreDevOps.Ldo.Desktop.Markup;
using Microsoft.Win32;

namespace LibreDevOps.Ldo.Desktop.Themes;

/// <summary>What Windows is set to, as far as the app's look goes.</summary>
public interface IWindowsLook
{
    /// <summary>Raised on the app's thread when any of it may have changed.</summary>
    event EventHandler? Changed;

    /// <summary>Whether Windows is set to light apps.</summary>
    bool AppsUseLight { get; }

    /// <summary>Whether one of Windows' contrast themes is on.</summary>
    bool HighContrast { get; }

    /// <summary>Windows' own text size (Accessibility, Text size), in percent: 100 to 225.</summary>
    int TextSize { get; }

    /// <summary>
    /// Whether Windows lets apps move things: its animation effects (Accessibility, Visual effects)
    /// on, and the app not shown over Remote Desktop.
    /// </summary>
    bool Animates { get; }
}

/// <summary>Reads what Windows is set to, and says when the person changes it.</summary>
public sealed class WindowsLook : IWindowsLook, IDisposable
{
    private const string Personalise = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string Accessibility = @"Software\Microsoft\Accessibility";
    private readonly Dispatcher dispatcher;

    /// <summary>Starts listening for changes.</summary>
    /// <param name="dispatcher">The app's thread, where a change is told.</param>
    public WindowsLook(Dispatcher dispatcher)
    {
        this.dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    /// <remarks>A Windows that has never said is taken as dark: the app's own first look.</remarks>
    public bool AppsUseLight
    {
        get
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(Personalise);
            return key?.GetValue("AppsUseLightTheme") is int light && light != 0;
        }
    }

    /// <inheritdoc />
    public bool HighContrast => SystemParameters.HighContrast;

    /// <inheritdoc />
    /// <remarks>WPF does not apply it by itself, as Windows' own apps do. Never set is 100.</remarks>
    public int TextSize
    {
        get
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(Accessibility);
            return key?.GetValue("TextScaleFactor") is int size ? Math.Clamp(size, 100, 225) : 100;
        }
    }

    /// <inheritdoc />
    public bool Animates => Motion.Allowed(SystemParameters.ClientAreaAnimation, SystemParameters.IsRemoteSession);

    /// <inheritdoc />
    public void Dispose() => SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;

    // Windows tells this on a thread of its own.
    private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.Accessibility or UserPreferenceCategory.VisualStyle)
        {
            _ = dispatcher.InvokeAsync(() => Changed?.Invoke(this, EventArgs.Empty));
        }
    }
}
