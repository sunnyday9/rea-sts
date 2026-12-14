namespace Spire.Core;

/// <summary>An immutable expedition captured on the decision thread.</summary>
public sealed class ExpeditionCheckpoint
{
    private readonly byte[] _json;
    internal ExpeditionCheckpoint(byte[] json) => _json = json;

    /// <summary>Atomically replaces a saved checkpoint, without observing live state.</summary>
    public void WriteTo(string path)
    {
        path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, _json);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (IOException) { } // Preserve the original write/replace failure.
            catch (UnauthorizedAccessException) { }
        }
    }
}
