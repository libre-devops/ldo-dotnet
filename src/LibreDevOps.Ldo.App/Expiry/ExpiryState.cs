namespace LibreDevOps.Ldo.App.Expiry;

/// <summary>Where a credential stands against the window chosen.</summary>
public enum ExpiryState
{
    /// <summary>It has ended.</summary>
    Ended,

    /// <summary>It ends within the window.</summary>
    Ending,

    /// <summary>It ends after the window.</summary>
    Fine,

    /// <summary>It never ends.</summary>
    NoEnd,

    /// <summary>A vault item turned off: nothing can use it, so its end does not matter.</summary>
    Disabled,
}
