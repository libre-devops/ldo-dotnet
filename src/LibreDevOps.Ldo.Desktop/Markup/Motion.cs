using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LibreDevOps.Ldo.Desktop.Markup;

/// <summary>
/// The app's few movements, and the one switch over them: a control easing to its hover, pressed
/// or chosen look, a page or a panel fading in as it opens, and a dot that breathes while something
/// is under way. While the switch is off nothing moves and every value is set at once: so it is
/// until the app follows Windows' own setting, and always in the tests and the pictures.
/// </summary>
/// <remarks>
/// Each movement runs from where the element is to the property's own value and holds nothing at
/// its end, so what is drawn once it stops is what the view says, and a later change (of state or
/// of theme) is never hidden under it. Only opacity and a few pixels of a render transform move,
/// never a size, so nothing is laid out again; and nothing waits for a movement to end.
/// </remarks>
public static class Motion
{
    /// <summary>
    /// The opacity an element eases to: <c>m:Motion.Opacity="0"</c> on a template's overlay, set to
    /// 1 by a trigger. The first value an element is given is where it starts.
    /// </summary>
    public static readonly DependencyProperty OpacityProperty = DependencyProperty.RegisterAttached(
        "Opacity", typeof(double), typeof(Motion), new PropertyMetadata(double.NaN, OnOpacity));

    /// <summary>A value that, each time it changes, fades the element in: the page on show, the step chosen.</summary>
    public static readonly DependencyProperty EnterOnProperty = DependencyProperty.RegisterAttached(
        "EnterOn", typeof(object), typeof(Motion), new PropertyMetadata(null, OnEnterOn));

    /// <summary>Whether the element fades in each time it is shown: a popup, an overlay, a panel that opens.</summary>
    public static readonly DependencyProperty AppearProperty = DependencyProperty.RegisterAttached(
        "Appear", typeof(bool), typeof(Motion), new PropertyMetadata(false, OnAppear));

    /// <summary>How far below its place, in pixels, an element starts as it fades in: none unless set.</summary>
    public static readonly DependencyProperty RiseProperty = DependencyProperty.RegisterAttached(
        "Rise", typeof(double), typeof(Motion), new PropertyMetadata(0.0));

    /// <summary>Whether the element breathes, slowly dimming and coming back, while something is under way.</summary>
    public static readonly DependencyProperty PulseProperty = DependencyProperty.RegisterAttached(
        "Pulse", typeof(bool), typeof(Motion), new PropertyMetadata(false, OnPulse));

    // How far a breath dims.
    private const double Dimmed = 0.35;

    // The smallest changes that show: a rise under half a pixel moves nothing once layout rounds
    // it, and opacity is drawn in 256 steps, so a change under one of them is not seen. Values
    // are compared against these, never for equality, as a double set by a binding may differ in
    // its last bits.
    private const double HalfPixel = 0.5;
    private const double AlphaStep = 1.0 / 255;

    // The few timings, named once. A control's change of look is quick, so it never lags the
    // pointer; a page or a panel coming in takes a little longer, still under a fifth of a second.
    private static readonly Duration Fast = new(TimeSpan.FromMilliseconds(100));
    private static readonly Duration Base = new(TimeSpan.FromMilliseconds(160));

    // Half a breath: dim, then back, about once every second and a half.
    private static readonly Duration Breath = new(TimeSpan.FromMilliseconds(800));

    // Quick at first and settling at the end, as Windows' own controls move; a breath eases both ways.
    private static readonly EasingFunctionBase EaseOut = Frozen(new CubicEase { EasingMode = EasingMode.EaseOut });
    private static readonly EasingFunctionBase EaseInOut = Frozen(new SineEase { EasingMode = EasingMode.EaseInOut });

    /// <summary>
    /// Whether anything moves. Off until the app follows Windows' own setting (see
    /// <see cref="Allowed" />), so the tests and the pictures always draw the final look.
    /// </summary>
    public static bool IsOn { get; set; }

    /// <summary>
    /// Whether Windows lets the app move things: not while its animation effects are off, nor over
    /// Remote Desktop, where every frame would be sent across the network.
    /// </summary>
    /// <param name="windowsAnimates">Whether Windows' animation effects are on.</param>
    /// <param name="remoteSession">Whether the app is shown over Remote Desktop.</param>
    /// <returns>True when the app may move things.</returns>
    public static bool Allowed(bool windowsAnimates, bool remoteSession) => windowsAnimates && !remoteSession;

    /// <summary>The opacity an element eases to.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Its opacity to ease to, or NaN when none is set.</returns>
    public static double GetOpacity(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(OpacityProperty);
    }

    /// <summary>Sets the opacity an element eases to.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">Its opacity to ease to.</param>
    public static void SetOpacity(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(OpacityProperty, value);
    }

    /// <summary>The value whose change fades an element in.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or null.</returns>
    public static object? GetEnterOn(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetValue(EnterOnProperty);
    }

    /// <summary>Sets the value whose change fades an element in.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value: a page, a step.</param>
    public static void SetEnterOn(DependencyObject element, object? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(EnterOnProperty, value);
    }

    /// <summary>Whether an element fades in each time it is shown.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True when it does.</returns>
    public static bool GetAppear(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(AppearProperty);
    }

    /// <summary>Sets whether an element fades in each time it is shown.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">True to fade it in.</param>
    public static void SetAppear(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(AppearProperty, value);
    }

    /// <summary>How far below its place an element starts as it fades in.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The distance, in pixels.</returns>
    public static double GetRise(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(RiseProperty);
    }

    /// <summary>Sets how far below its place an element starts as it fades in.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The distance, in pixels: a few at most.</param>
    public static void SetRise(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RiseProperty, value);
    }

    /// <summary>Whether an element breathes.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True while it does.</returns>
    public static bool GetPulse(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(PulseProperty);
    }

    /// <summary>Sets whether an element breathes.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">True while something is under way.</param>
    public static void SetPulse(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PulseProperty, value);
    }

    /// <summary>
    /// Fades an element in from clear, rising into place by its <see cref="RiseProperty">Rise</see>,
    /// while motion is on. While it is off the element is left as it is.
    /// </summary>
    /// <param name="element">The element coming in.</param>
    public static void Enter(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!IsOn)
        {
            return;
        }

        element.BeginAnimation(UIElement.OpacityProperty, From(0, Base));
        double rise = GetRise(element);
        if (Math.Abs(rise) >= HalfPixel && Shift(element) is { } shift)
        {
            shift.BeginAnimation(TranslateTransform.YProperty, From(rise, Base));
        }
    }

    private static void OnOpacity(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not UIElement element || e.NewValue is not double opacity || double.IsNaN(opacity))
        {
            return;
        }

        // A control just made starts in its look, so nothing fades as a page opens. Otherwise it
        // moves from where it is now, part way through an earlier movement or not. The value is the
        // element's own (a current value would not stick under a movement, and would be lost as
        // the movement was taken away), and only this ever sets it.
        bool first = e.OldValue is double before && double.IsNaN(before);
        double now = element.Opacity;
        element.Opacity = opacity;
        element.BeginAnimation(UIElement.OpacityProperty, IsOn && !first && Math.Abs(now - opacity) >= AlphaStep ? From(now, Fast) : null);
    }

    // The first page or step is there as the view opens: only a change of it comes in.
    private static void OnEnterOn(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is UIElement element && e.OldValue is not null && e.NewValue is not null)
        {
            Enter(element);
        }
    }

    private static void OnAppear(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is UIElement element)
        {
            element.IsVisibleChanged -= OnShown;
            if (e.NewValue is true)
            {
                element.IsVisibleChanged += OnShown;
            }
        }
    }

    private static void OnShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && sender is UIElement element)
        {
            Enter(element);
        }
    }

    // A breath that outlived its element would keep the app drawing for nothing: it stops as the
    // element leaves the window, and starts again if it comes back still under way.
    private static void OnPulse(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        element.Loaded -= OnPulseLoaded;
        element.Unloaded -= OnPulseUnloaded;
        if (e.NewValue is true)
        {
            element.Loaded += OnPulseLoaded;
            element.Unloaded += OnPulseUnloaded;
        }

        Breathe(element, e.NewValue is true);
    }

    private static void OnPulseLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is UIElement element)
        {
            Breathe(element, GetPulse(element));
        }
    }

    private static void OnPulseUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is UIElement element)
        {
            Breathe(element, false);
        }
    }

    // While it lasts the opacity goes down to dimmed and back, over and over; when it ends the
    // breath is taken away and the element is at its own opacity at once.
    private static void Breathe(UIElement element, bool on) =>
        element.BeginAnimation(UIElement.OpacityProperty, on && IsOn
            ? new DoubleAnimation
            {
                To = Dimmed,
                Duration = Breath,
                EasingFunction = EaseInOut,
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
            }
            : null);

    // From a value to the property's own (no To is given, so it ends at whatever the property is
    // then), holding nothing once there.
    private static DoubleAnimation From(double from, Duration duration) => new()
    {
        From = from,
        Duration = duration,
        EasingFunction = EaseOut,
        FillBehavior = FillBehavior.Stop,
    };

    // The element's own move, made the first time it rises. An element with a transform of
    // another kind keeps it, and only fades.
    private static TranslateTransform? Shift(UIElement element)
    {
        if (element.RenderTransform is TranslateTransform { IsFrozen: false } own)
        {
            return own;
        }

        if (element.RenderTransform is { Value.IsIdentity: false })
        {
            return null;
        }

        TranslateTransform made = new();
        element.RenderTransform = made;
        return made;
    }

    private static EasingFunctionBase Frozen(EasingFunctionBase ease)
    {
        ease.Freeze();
        return ease;
    }
}
