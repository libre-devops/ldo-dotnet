namespace LibreDevOps.Ldo.Core.Http;

/// <summary>How an attempt ended.</summary>
internal enum AttemptKind
{
    /// <summary>The service answered, with whatever status.</summary>
    Answered,

    /// <summary>No answer: the attempt ran out of time, or the connection failed.</summary>
    NoAnswer,

    /// <summary>The service's certificate was not trusted. Nothing was sent, and trying again cannot help.</summary>
    CertificateFailure,
}
