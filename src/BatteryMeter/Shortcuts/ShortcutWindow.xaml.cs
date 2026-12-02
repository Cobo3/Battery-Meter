using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using BatteryMeter.Popup;

namespace BatteryMeter.Shortcuts;

/// <summary>Records a new shortcut from the keys the user presses.</summary>
internal partial class ShortcutWindow : Window
{
    const string RequirementHint = "Use Ctrl, Alt or Win together with another key. Esc cancels.";

    readonly ShortcutService shortcuts;
    readonly Action<Shortcut?> saved;
    readonly HeldModifiers held = new();
    KeyboardCapture? capture;

    /// <param name="saved">Called with the new shortcut (null when removed) once Windows accepted it.</param>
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

    void OnCancelClick(object sender, RoutedEventArgs e) => Close();

    void Save(Shortcut? shortcut)
    {
        saved(shortcut);
        Close();
    }
}
