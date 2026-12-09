namespace ProceduralFlora.Processing;

/// <summary>Coordinates latest-request-wins rendering on a single owning thread.</summary>
/// <remarks>Call all coordinator methods on the owner thread (the desktop dispatcher). Workers receive
/// only their request token. The request owner must call <see cref="Finish"/> after all work ends.</remarks>
public sealed class RenderWorkCoordinator
{
    private Request? _current;
    private long _revision;

    /// <summary>True until a successful current request has committed the requested geometry.</summary>
    public bool GeometryDirty { get; private set; } = true;

    /// <summary>One operation's cancellation source and monotonic identity.</summary>
    public sealed class Request
    {
        internal readonly CancellationTokenSource Source = new();
        internal Request(long revision) => Revision = revision;
        /// <summary>Increasing identity assigned at request creation.</summary>
        public long Revision { get; }
        /// <summary>Token for cooperative worker cancellation.</summary>
        public CancellationToken Token => Source.Token;
    }

    /// <summary>Supersedes any earlier request and optionally invalidates cached geometry.</summary>
    /// <param name="invalidateGeometry">True for seed or generation-control changes.</param>
    /// <returns>New request owned by the caller until Finish.</returns>
    public Request Begin(bool invalidateGeometry)
    {
        if (invalidateGeometry) GeometryDirty = true;
        Cancel();
        return _current = new Request(++_revision);
    }

    /// <summary>Checks whether a result is still eligible to update the owner.</summary>
    /// <param name="request">Completed or pending request.</param>
    /// <returns>True only for the current, uncancelled request.</returns>
    public bool IsCurrent(Request request) => ReferenceEquals(_current, request) && !request.Source.IsCancellationRequested;

    /// <summary>Marks cached geometry valid only after the current request succeeds.</summary>
    /// <param name="request">Request whose geometry was committed.</param>
    public void MarkGeometryCurrent(Request request)
    {
        if (IsCurrent(request)) GeometryDirty = false;
    }

    /// <summary>Cancels the current request without disposing its token while workers may still use it.</summary>
    public void Cancel()
    {
        var previous = _current;
        _current = null;
        previous?.Source.Cancel();
    }

    /// <summary>Releases a request after its worker and continuations have stopped using its token.</summary>
    /// <param name="request">Request to release exactly once.</param>
    public void Finish(Request request)
    {
        if (ReferenceEquals(_current, request)) _current = null;
        request.Source.Dispose();
    }
}
