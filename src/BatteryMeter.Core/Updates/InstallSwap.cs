namespace BatteryMeter.Updates;

/// <summary>Swaps the new version in by renames, for a file (the Windows exe) or a directory (the Mac app bundle).</summary>
internal static class InstallSwap
{
    /// <summary>
    /// Moves <paramref name="target"/> to <paramref name="backup"/> (replacing an old one) and
    /// <paramref name="replacement"/> to <paramref name="target"/>. If the second move fails, the first is undone.
    /// A running exe can be renamed on Windows, though not overwritten.
    /// </summary>
    public static void Replace(string target, string replacement, string backup)
    {
        Delete(backup);
        Move(target, backup);
        try
        {
            Move(replacement, target);
        }
        catch
        {
            Move(backup, target);
            throw;
        }
    }

    public static void Delete(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
        else
            File.Delete(path); // No error if it isn't there.
    }

    /// <summary>For <see cref="IUpdateInstaller.CleanUp"/>: a file still in use stays for next time.</summary>
    public static void TryDelete(string path)
    {
        try
        {
            Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning($"Couldn't delete {path}: {e.Message}");
        }
    }

    static void Move(string from, string to)
    {
        if (Directory.Exists(from))
            Directory.Move(from, to);
        else
            File.Move(from, to);
    }
}
