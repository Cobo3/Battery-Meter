namespace BatteryMeter.Shortcuts;

/// <summary>The user's shortcut, if any, registered with Windows.</summary>
internal sealed class ShortcutService(Action pressed) : IDisposable
{
    GlobalHotkey? hotkey;

    public Shortcut? Current { get; private set; }

    /// <summary>False when there is no shortcut, or another app already uses it.</summary>
    public bool IsActive => hotkey?.IsRegistered == true;

    /// <summary>Takes the saved shortcut at startup, even if another app holds it now; <see cref="IsActive"/> tells.</summary>
    public void Load(Shortcut? shortcut) => Register(shortcut);

    /// <param name="shortcut">Null removes the shortcut.</param>
    /// <returns>False, keeping the previous shortcut, when another app already uses this one.</returns>
    public bool TrySet(Shortcut? shortcut)
    {
        var previous = Current;
        Register(shortcut);
        if (shortcut is null || IsActive)
            return true;

        Register(previous);
        return false;
    }

    /// <summary>Lets the keys through to the app while the user records a new shortcut.</summary>
    public void Suspend() => Unregister();

    public void Resume() => Register(Current);

    void Register(Shortcut? shortcut)
    {
        Unregister();
        Current = shortcut;
        if (shortcut is not null)
            hotkey = new GlobalHotkey(shortcut, pressed);
    }

    void Unregister()
    {
        hotkey?.Dispose();
        hotkey = null;
    }

    public void Dispose() => Unregister();
}
