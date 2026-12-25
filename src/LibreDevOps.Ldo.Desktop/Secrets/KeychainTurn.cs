using System.IO;

namespace LibreDevOps.Ldo.Desktop.Secrets;

/// <summary>
/// A turn at changing Windows Credential Manager, shared through a named mutex with the other
/// tools that change it the same way: ldo, ldo-go and LibreDevOpsHelpers take the same one, so
/// none of them changes a credential at the same moment as another. It guards against a rare
/// fault, so a turn that can't be had in time, as when a program holding it hangs, is done without.
/// </summary>
internal sealed class KeychainTurn : IDisposable
{
    /// <summary>The name the ldo tools share.</summary>
    public const string Shared = @"Local\ldo-keychain";

    private readonly Mutex? turn;

    private KeychainTurn(string name, TimeSpan wait)
    {
        try
        {
            turn = new Mutex(false, name);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            return;
        }

        try
        {
            Held = turn.WaitOne(wait);
        }
        catch (AbandonedMutexException)
        {
            // Whoever had it ended without giving it back, and it is ours now.
            Held = true;
        }
    }

    /// <summary>Whether the turn was had, rather than done without.</summary>
    public bool Held { get; }

    /// <summary>Waits for the turn, and holds it until disposed of, on the same thread.</summary>
    /// <param name="name">The mutex's name.</param>
    /// <param name="wait">How long to wait before going on without it.</param>
    /// <returns>The turn.</returns>
    public static KeychainTurn Take(string name, TimeSpan wait) => new(name, wait);

    /// <inheritdoc />
    public void Dispose()
    {
        if (Held)
        {
            turn!.ReleaseMutex();
        }

        turn?.Dispose();
    }
}
