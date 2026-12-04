using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using BatteryMeter.Mac.Popup;

namespace BatteryMeter.Mac.Shortcuts;

/// <summary>
/// Records a new shortcut from the keys the user presses. It stays open after saving one, so the user sees
/// it worked and can try another; Esc, Close or clicking elsewhere closes it.
/// </summary>
internal sealed class ShortcutWindow : Window
{
    const string RequirementHint = "Use ⌃, ⌥ or ⌘ together with another key. Esc closes.";

    readonly ShortcutService shortcuts;
    readonly Action<MacShortcut?> saved;
    readonly TextBlock combination = new() { FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Palette.Text };
    readonly Border combinationBox;
    readonly TextBlock hint = new() { FontSize = 11, Margin = new Thickness(0, 6, 0, 12), TextWrapping = TextWrapping.Wrap };
    readonly Button removeButton;
    bool closing;

    /// <param name="saved">Called with each new shortcut (null when removed) once macOS accepted it.</param>
    public ShortcutWindow(ShortcutService shortcuts, Action<MacShortcut?> saved)
    {
        this.shortcuts = shortcuts;
        this.saved = saved;

        Title = "Battery Meter shortcut";
        Width = 320;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        WindowDecorations = WindowDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];

        combinationBox = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(8), Child = combination };
        removeButton = DialogButton("Remove shortcut", OnRemove);
        var closeButton = DialogButton("Close", Close);

        Content = new Border
        {
            Background = Palette.Background,
            BorderBrush = Palette.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16, 12, 16, 14),
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = "Press the shortcut that opens Battery Meter", Foreground = Palette.SecondaryText, Margin = new Thickness(0, 0, 0, 10) },
                    combinationBox,
                    hint,
                    new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { removeButton, closeButton } },
                },
            },
        };

        combination.Text = shortcuts.Current?.ToString() ?? "None";
        ShowHint(RequirementHint);
        removeButton.IsEnabled = shortcuts.Current is not null;

        shortcuts.Suspend(); // So pressing the current shortcut reaches this window.
        Closing += (_, _) => closing = true;
        Closed += (_, _) => shortcuts.Resume();
        Deactivated += (_, _) =>
        {
            if (!closing)
                Close();
        };
        SizeChanged += (_, _) => MenuBarCorner.Place(this);
        // Tunnel: see the keys before any button does (Space and Return would press one).
        AddHandler(KeyDownEvent, OnKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
    }

    static Button DialogButton(string text, Action click)
    {
        var button = new Button { Content = text, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 4), Focusable = false };
        button.Click += (_, _) => click();
        return button;
    }

    void OnKeyDown(object? sender, KeyEventArgs e)
    {
        e.Handled = true;
        var modifiers = MacShortcut.ModifiersFrom(e.KeyModifiers);

        if (e.Key == Key.Escape && modifiers == MacModifiers.None)
        {
            Close();
            return;
        }

        if (MacShortcut.IsModifierKey(e.PhysicalKey))
        {
            combination.Text = MacShortcut.Describe(modifiers, null);
            return;
        }

        var shortcut = new MacShortcut(modifiers, e.PhysicalKey);
        combination.Text = shortcut.ToString();
        if (shortcut.Problem is { } problem)
            ShowHint(problem, isProblem: true);
        else if (!shortcuts.TrySet(shortcut))
            ShowHint($"{shortcut} is already taken by another app. Try another.", isProblem: true);
        else
        {
            shortcuts.Suspend(); // Registered, so it's free; keys keep coming here until the window closes.
            Save(shortcut);
        }
    }

    void ShowHint(string text, bool isProblem = false)
    {
        hint.Text = text;
        hint.Foreground = isProblem ? Palette.Problem : Palette.SecondaryText;
        combinationBox.BorderBrush = isProblem ? Palette.Problem : Palette.Accent;
    }

    void OnRemove()
    {
        shortcuts.TrySet(null);
        Save(null);
    }

    void Save(MacShortcut? shortcut)
    {
        saved(shortcut);
        combination.Text = shortcut?.ToString() ?? "None";
        ShowHint(shortcut is null ? "Shortcut removed. Press a combination to set a new one." : "Saved. Press another combination to change it.");
        removeButton.IsEnabled = shortcut is not null;
    }
}
