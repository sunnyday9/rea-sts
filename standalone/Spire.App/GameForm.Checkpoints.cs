namespace Spire.App;

public sealed partial class GameForm
{
    private readonly ExpeditionCheckpoints _checkpoints = new(Path.Combine(AppContext.BaseDirectory, "userdata", "run.json"));
    private bool _waitingToClose, _checkpointCloseReady;

    private async void CloseAfterCheckpoint(object? sender, FormClosingEventArgs e)
    {
        if (_previewMode || _checkpointCloseReady) return;
        e.Cancel = true;
        if (_waitingToClose) return;
        _waitingToClose = true;
        UseWaitCursor = true;
        try
        {
            if (!Save()) return;
            await _checkpoints.FlushAsync();
            _checkpointCloseReady = true;
            BeginInvoke((Action)Close);
        }
        catch (Exception error)
        {
            _saveError = "Save failed: " + error.Message;
            _pause = true;
            Toast("The latest checkpoint could not be saved. Your expedition remains open; retry saving before quitting.", 9);
        }
        finally
        {
            // Keep input frozen until the queued Close runs; otherwise a queued
            // click could create a newer decision after the final flush.
            if (!_checkpointCloseReady) { _waitingToClose = false; UseWaitCursor = false; }
        }
    }

    private void DrawCheckpointStatus(Graphics g)
    {
        if (_previewMode) return;
        CheckpointStatus status = _checkpoints.Status;
        if (status.Error is string error)
        {
            Label(g, "Save failed: " + error, 495, 78, 500, 31, 12, Color.FromArgb(244, 156, 127), align: StringAlignment.Far);
            Button(g, new(1010, 78, 218, 32), "RETRY SAVE", () => _checkpoints.Retry(), size: 12);
        }
        else if (status.Pending || _waitingToClose)
            Label(g, "Saving…", 1010, 78, 218, 31, 12, Art.Gold, align: StringAlignment.Far);
    }
}
