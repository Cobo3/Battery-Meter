using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using BatteryMeter.Popup;

namespace BatteryMeter.Shortcuts;

/// <summary>
/// Records a new shortcut from the keys the user presses. It stays open after saving one, so the user sees
/// it worked and can try another; Esc, Close or clicking elsewhere closes it.
/// </summary>
internal partial class ShortcutWindow : Window
{
    const string RequirementHint = "Use Ctrl, Alt or Win together with another key. Esc closes.";

    readonly ShortcutService shortcuts;
    readonly Action<Shortcut?> saved;
    readonly HeldModifiers held = new();
    KeyboardCapture? capture;

    /// <param name="saved">Called with each new shortcut (null when removed) once Windows accepted it.</param>
    public ShortcutWindow(ShortcutService shortcuts, Action<Shortcut?> saved)
    {
        InitializeComponent();
        this.shortcuts = shortcuts;
        this.saved = saved;

        Combination.Text = shortcuts.Current?.ToString() ?? "None";
        ShowHint(RequirementHint);
        RemoveButton.IsEnabled = shortcuts.Current is not null;

        shortcuts.Suspend();
        // Capturing only while on screen: a capture left behind would take every key from the user.
        Loaded += (_, _) => capture = new KeyboardCapture(OnKey);
        Closed += (_, _) =>
        {
            capture?.Dispose();
            shortcuts.Resume();
        };
        // Closing deactivates the window too, and Close throws on a window already closing.
        var closing = false;
        Closing += (_, _) => closing = true;
        Deactivated += (_, _) =>
        {
            if (!closing)
                Close();
        };
        SizeChanged += (_, _) => ScreenCorner.Place(this);
    }

    void OnKey(Key key, bool isDown)
    {
        held.Change(key, isDown);
        if (!isDown)
            return;

        if (key == Key.Escape && held.Modifiers == ModifierKeys.None)
        {
            Close();
            return;
        }

        if (Shortcut.IsModifierKey(key))
        {
            Combination.Text = Shortcut.Describe(held.Modifiers, null);
            return;
        }

        var shortcut = new Shortcut(held.Modifiers, key);
        Combination.Text = shortcut.ToString();
        if (shortcut.Problem is { } problem)
            ShowHint(problem, isProblem: true);
        else if (!shortcuts.TrySet(shortcut))
            ShowHint($"{shortcut} is already taken by Windows or another app. Try another.", isProblem: true);
        else
            Save(shortcut);
    }

    void ShowHint(string text, bool isProblem = false)
    {
        Hint.Text = text;
        Hint.Foreground = (Brush)FindResource(isProblem ? "ProblemText" : "SecondaryText");
        CombinationBox.BorderBrush = (Brush)FindResource(isProblem ? "ProblemText" : "Accent");
    }

    void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        shortcuts.TrySet(null);
        Save(null);
    }

    void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    void Save(Shortcut? shortcut)
    {
        saved(shortcut);
        Combination.Text = shortcut?.ToString() ?? "None";
        ShowHint(shortcut is null ? "Shortcut removed. Press a combination to set a new one." : "Saved. Press another combination to change it.");
        RemoveButton.IsEnabled = shortcut is not null;
    }
}
