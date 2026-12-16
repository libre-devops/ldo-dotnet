namespace LibreDevOps.Ldo.Core.Http;

/// <summary>When a request may be sent a second time.</summary>
internal enum Resend
{
    /// <summary>A read: sending it again changes nothing, so it is sent again after any failure that may pass.</summary>
    WhenSafe,

    /// <summary>A write: sent again only when the service said it did not take it (a 429 or a 401).</summary>
    OnlyWhenRefused,
}
