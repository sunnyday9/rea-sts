using Spire.Core;

namespace Spire.App;

internal sealed record CheckpointStatus(bool Pending, string? Error, long Requested, long Saved);

// Single writer, latest pending snapshot. Live state never crosses to the worker.
// Failed snapshots remain available for retry; callers await FlushAsync on quit.
internal sealed class ExpeditionCheckpoints(string path)
{
    private readonly object _gate = new();
    private (long Revision, ExpeditionCheckpoint Data)? _pending;
    private Task _worker = Task.CompletedTask;
    private bool _running;
    private long _requested, _saved;
    private string? _error;
    internal CheckpointStatus Status { get { lock (_gate) return new(_saved < _requested, _error, _requested, _saved); } }

    internal void Request(GameSession game)
    {
        ExpeditionCheckpoint captured = game.CaptureCheckpoint();
        lock (_gate)
        {
            _pending = (++_requested, captured);
            if (!_running) StartWriter();
        }
    }
    internal void Retry() { lock (_gate) { if (!_running && _pending is not null) StartWriter(); } }
    private void StartWriter() { _running = true; _worker = Task.Run(WritePending); }
    private void WritePending()
    {
        while (true)
        {
            (long Revision, ExpeditionCheckpoint Data) next;
            lock (_gate)
            {
                if (_pending is not { } item) { _running = false; return; }
                next = item; _pending = null;
            }
            try { next.Data.WriteTo(path); }
            catch (Exception error)
            {
                lock (_gate)
                {
                    // A newer captured snapshot takes precedence over a failed older one.
                    _pending ??= next;
                    _error = error.Message; _running = false;
                }
                return;
            }
            lock (_gate) { _saved = next.Revision; _error = null; }
        }
    }
    internal async Task FlushAsync()
    {
        // One retry is allowed when flushing an already failed, stopped writer.
        Retry();
        while (true)
        {
            Task worker;
            lock (_gate) worker = _worker;
            await worker.ConfigureAwait(false);
            lock (_gate)
            {
                if (_error is not null && !_running) throw new IOException(_error);
                if (!_running && _pending is null) return;
            }
        }
    }
}
