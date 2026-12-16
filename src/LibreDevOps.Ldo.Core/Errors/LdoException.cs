using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>An error of ours: what went wrong and what to do about it, both from the text catalogue.</summary>
/// <remarks>Every kind of error lives in this namespace: the constructor cannot be reached from another assembly.</remarks>
public abstract class LdoException : Exception
{
    private protected LdoException(Phrase what, Phrase? hint, Exception? inner)
        : base(what.ToString(), inner)
    {
        What = what;
        Hint = hint;
    }

    /// <summary>What went wrong.</summary>
    public Phrase What { get; }

    /// <summary>What to do about it, when there is something to say.</summary>
    public Phrase? Hint { get; }

    /// <summary>The id of the sentence in <see cref="What"/>. A test compares this, never the sentence.</summary>
    public string Code => What.Code;
}
