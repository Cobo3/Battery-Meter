using System.Diagnostics;
using System.Globalization;

namespace BatteryMeter.Updates;

/// <summary>
/// The new version starts while the old one still runs, holding the single-instance mutex and the shortcut:
/// the old one passes its process id, and the new one waits for it to exit before going on.
/// </summary>
internal static class Relaunch
{
    const string Option = "--updated-from";

    public static string[] Arguments(int previousProcessId) => [Option, previousProcessId.ToString(CultureInfo.InvariantCulture)];

    public static int? PreviousProcessId(IReadOnlyList<string> args)
    {
        for (var i = 0; i < args.Count - 1; i++)
            if (args[i] == Option && int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var id))
                return id;
        return null;
    }

    /// <returns>True if this run follows an update.</returns>
    public static bool WaitForPreviousInstance(IReadOnlyList<string> args)
    {
        if (PreviousProcessId(args) is not { } id)
            return false;
        try
        {
            using var previous = Process.GetProcessById(id);
            previous.WaitForExit(TimeSpan.FromSeconds(15));
        }
        catch (ArgumentException)
        {
            // Already gone.
        }
        return true;
    }
}
