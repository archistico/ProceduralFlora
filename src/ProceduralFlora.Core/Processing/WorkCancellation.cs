namespace ProceduralFlora.Processing;

/// <summary>Flows a cancellation token through synchronous geometry helpers and parallel render stages.</summary>
/// <remarks>Each public operation establishes a scope; nested operations without a token inherit it.
/// No mutable geometry or random state is stored here. Scopes are restored even on exceptions.</remarks>
internal sealed class WorkCancellation : IDisposable
{
    private static readonly AsyncLocal<CancellationToken> Current = new();
    private readonly CancellationToken _previous;

    /// <summary>Establishes a logical cancellation scope while preserving the previous scope.</summary>
    /// <param name="token">Explicit cancellable token, or a token without cancellation capability to inherit the previous scope.</param>
    /// <remarks>A cancelled effective token throws before the current scope is replaced.</remarks>
    private WorkCancellation(CancellationToken token)
    {
        _previous = Current.Value;
        var effective = token.CanBeCanceled ? token : _previous;
        effective.ThrowIfCancellationRequested();
        Current.Value = effective;
    }

    /// <summary>Establishes an operation's cancellation context.</summary>
    /// <param name="token">Token supplied by the caller; default inherits the enclosing operation.</param>
    /// <returns>Scope to dispose on the same logical execution flow.</returns>
    internal static WorkCancellation Enter(CancellationToken token) => new(token);

    /// <summary>Token of the current logical operation, including parallel child work.</summary>
    internal static CancellationToken Token => Current.Value;

    /// <summary>Interrupts the operation at a safe checkpoint without publishing partial output.</summary>
    internal static void Check() => Token.ThrowIfCancellationRequested();

    /// <summary>Restores the enclosing operation's token.</summary>
    public void Dispose() => Current.Value = _previous;
}
