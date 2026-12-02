using System.Windows;
using System.Windows.Input;
using BatteryMeter.Popup;

namespace BatteryMeter.Shortcuts;

/// <summary>Records a new shortcut from the keys the user presses.</summary>
internal partial class ShortcutWindow : Window
{
    const string RequirementHint = "Use Ctrl, Alt or Win together with another key. Esc cancels.";

    readonly ShortcutService shortcuts;
    readonly Action<Shortcut?> saved;

    /// <param name="saved">Called with the new shortcut (null when removed) once Windows accepted it.</param>
    public ShortcutWindow(ShortcutService shortcuts, Action<Shortcut?> saved)
    {
        InitializeComponent();
        this.shortcuts = shortcuts;
        this.saved = saved;

        Combination.Text = shortcuts.Current?.ToString() ?? "None";
        Hint.Text = RequirementHint;
        RemoveButton.IsEnabled = shortcuts.Current is not null;

        shortcuts.Suspend();
        Closed += (_, _) => shortcuts.Resume();
        Deactivated += (_, _) => Close();
        SizeChanged += (_, _) => ScreenCorner.Place(this);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        e.Handled = true; // Alt and F10 would otherwise open the (non-existent) window menu.
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var modifiers = Keyboard.Modifiers;

        if (key == Key.Escape && modifiers == ModifierKeys.None)
        {
            Close();
            return;
        }

        if (Shortcut.IsModifierKey(key))
        {
            Combination.Text = Shortcut.Describe(modifiers, null);
            return;
        }

        var shortcut = new Shortcut(modifiers, key);
        Combination.Text = shortcut.ToString();
        if (!shortcut.HasRequiredModifier)
            Hint.Text = RequirementHint;
        else if (!shortcuts.TrySet(shortcut))
            Hint.Text = $"{shortcut} is already used by another app. Try another.";
        else
            Save(shortcut);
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
