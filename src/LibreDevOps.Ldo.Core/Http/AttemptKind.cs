namespace LibreDevOps.Ldo.Core.Http;

/// <summary>How an attempt ended.</summary>
internal enum AttemptKind
{
    /// <summary>The service answered, with whatever status.</summary>
    Answered,

    /// <summary>No answer: the connection failed.</summary>
    NoAnswer,

    /// <summary>No answer in the time an attempt is given. The service may still be working on it.</summary>
    TimedOut,

    /// <summary>The service's certificate was not trusted. Nothing was sent, and trying again cannot help.</summary>
    CertificateFailure,
}
