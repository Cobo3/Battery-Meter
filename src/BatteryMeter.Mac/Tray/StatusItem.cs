using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace BatteryMeter.Mac.Tray;

/// <summary>A menu bar entry for one line of the menu: a checkbox when <see cref="Checked"/> isn't null.</summary>
internal sealed record StatusMenuItem(string Title, Action Click, bool? Checked = null);

/// <summary>
/// An NSStatusItem driven directly: Avalonia's TrayIcon on macOS only attaches a menu, which then takes every click.
/// A left click raises <see cref="LeftClicked"/>; a right click, or Control-click, opens the menu.
/// </summary>
internal sealed unsafe class StatusItem : IDisposable
{
    const nint SquareLength = -2; // NSSquareStatusItemLength
    const nint LeftMouseUp = 2, RightMouseUp = 4; // NSEventType
    const nint ControlKeyFlag = 1 << 18; // NSEventModifierFlagControl
    const nint ControlStateOn = 1, ControlStateOff = 0;

    /// <summary>Only one menu bar icon per app: the runtime class's methods find it here.</summary>
    static StatusItem? current;

    readonly IntPtr item;
    readonly IntPtr button;
    readonly IntPtr target;
    readonly Func<IReadOnlyList<StatusMenuItem?>> menuItems;
    IReadOnlyList<StatusMenuItem?> shownItems = [];

    /// <param name="menuItems">Built each time the menu opens; null entries are separators.</param>
    public StatusItem(Func<IReadOnlyList<StatusMenuItem?>> menuItems)
    {
        if (current is not null)
            throw new InvalidOperationException("Only one status item at a time.");
        this.menuItems = menuItems;

        using var pool = ObjC.Pool();
        var statusBar = ObjC.Send(ObjC.Class("NSStatusBar"), "systemStatusBar");
        item = ObjC.Send(ObjC.SendDouble(statusBar, ObjC.Selector("statusItemWithLength:"), SquareLength), "retain");
        button = ObjC.Send(item, "button");
        target = ObjC.Send(ObjC.Send(TargetClass(), "alloc"), "init");
        ObjC.Send(button, "setTarget:", target);
        ObjC.Send(button, "setAction:", ObjC.Selector("clicked:"));
        ObjC.Send(button, "sendActionOn:", 1 << (int)LeftMouseUp | 1 << (int)RightMouseUp);
        current = this;
    }

    public event Action? LeftClicked;

    public string ToolTip
    {
        set
        {
            using var pool = ObjC.Pool();
            ObjC.Send(button, "setToolTip:", ObjC.String(value));
        }
    }

    /// <summary>Sizes the image to the menu bar like Avalonia's TrayIcon did: a third taller than the menu font.</summary>
    public void SetImage(byte[] png, bool isTemplate)
    {
        using var pool = ObjC.Pool();
        IntPtr image;
        fixed (byte* bytes = png)
        {
            var data = ObjC.Send(ObjC.Class("NSData"), "dataWithBytes:length:", (IntPtr)bytes, png.Length);
            image = ObjC.Send(ObjC.Send(ObjC.Class("NSImage"), "alloc"), "initWithData:", data);
        }
        var font = ObjC.SendDouble(ObjC.Class("NSFont"), ObjC.Selector("menuFontOfSize:"), 0);
        var side = Math.Floor(ObjC.SendReturningDouble(font, ObjC.Selector("pointSize"), 0) * 4 / 3);
        ObjC.SendSize(image, ObjC.Selector("setSize:"), new ObjC.Size(side, side));
        ObjC.Send(image, "setTemplate:", isTemplate ? 1 : 0);
        ObjC.Send(button, "setImage:", image);
        ObjC.Send(image, "release");
    }

    void OnClicked()
    {
        var app = ObjC.Send(ObjC.Class("NSApplication"), "sharedApplication");
        var currentEvent = ObjC.Send(app, "currentEvent");
        var type = ObjC.Send(currentEvent, "type");
        var control = (ObjC.Send(currentEvent, "modifierFlags") & ControlKeyFlag) != 0;
        if (type == RightMouseUp || control)
            ShowMenu();
        else
        {
            // A menu bar app isn't active until it is told to be: without this the popup would open behind the frontmost app.
            ObjC.Send(app, "activateIgnoringOtherApps:", 1);
            Post(LeftClicked);
        }
    }

    void ShowMenu()
    {
        using var pool = ObjC.Pool();
        shownItems = menuItems();
        var menu = ObjC.Send(ObjC.Send(ObjC.Class("NSMenu"), "alloc"), "initWithTitle:", ObjC.String(""));
        for (var i = 0; i < shownItems.Count; i++)
        {
            if (shownItems[i] is not { } entry)
            {
                ObjC.Send(menu, "addItem:", ObjC.Send(ObjC.Class("NSMenuItem"), "separatorItem"));
                continue;
            }
            var menuItem = ObjC.Send(ObjC.Send(ObjC.Class("NSMenuItem"), "alloc"), "initWithTitle:action:keyEquivalent:",
                ObjC.String(entry.Title), ObjC.Selector("menuItemClicked:"), ObjC.String(""));
            ObjC.Send(menuItem, "setTarget:", target);
            ObjC.Send(menuItem, "setTag:", i);
            if (entry.Checked is { } isChecked)
                ObjC.Send(menuItem, "setState:", isChecked ? ControlStateOn : ControlStateOff);
            ObjC.Send(menu, "addItem:", menuItem);
            ObjC.Send(menuItem, "release");
        }

        // The menu shows, highlighted under the icon, only while it is the item's own; performClick returns once it closes.
        ObjC.Send(item, "setMenu:", menu);
        ObjC.Send(button, "performClick:", IntPtr.Zero);
        ObjC.Send(item, "setMenu:", IntPtr.Zero);
        ObjC.Send(menu, "release");
    }

    void OnMenuItemClicked(IntPtr menuItem)
    {
        var tag = (int)ObjC.Send(menuItem, "tag");
        if (tag >= 0 && tag < shownItems.Count && shownItems[tag] is { } entry)
            Post(entry.Click);
    }

    /// <summary>Runs after AppKit's click handling has unwound: Quit, for one, mustn't shut down from inside it.</summary>
    static void Post(Action? action)
    {
        if (action is not null)
            Dispatcher.UIThread.Post(action);
    }

    static IntPtr TargetClass()
    {
        const string name = "BatteryMeterStatusItemTarget";
        var existing = ObjC.Class(name);
        if (existing != IntPtr.Zero)
            return existing;

        var cls = ObjC.objc_allocateClassPair(ObjC.Class("NSObject"), name, 0);
        delegate* unmanaged[Cdecl]<IntPtr, IntPtr, IntPtr, void> clicked = &Clicked;
        delegate* unmanaged[Cdecl]<IntPtr, IntPtr, IntPtr, void> menuItemClicked = &MenuItemClicked;
        ObjC.class_addMethod(cls, ObjC.Selector("clicked:"), (IntPtr)clicked, "v@:@");
        ObjC.class_addMethod(cls, ObjC.Selector("menuItemClicked:"), (IntPtr)menuItemClicked, "v@:@");
        ObjC.objc_registerClassPair(cls);
        return cls;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static void Clicked(IntPtr self, IntPtr selector, IntPtr sender) => Guard(() => current?.OnClicked());

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static void MenuItemClicked(IntPtr self, IntPtr selector, IntPtr sender) => Guard(() => current?.OnMenuItemClicked(sender));

    static void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            // An exception must not cross back into AppKit.
            System.Diagnostics.Trace.TraceError($"Menu bar icon handler failed: {e}");
        }
    }

    public void Dispose()
    {
        if (current != this)
            return;
        current = null;
        using var pool = ObjC.Pool();
        ObjC.Send(ObjC.Send(ObjC.Class("NSStatusBar"), "systemStatusBar"), "removeStatusItem:", item);
        ObjC.Send(button, "setTarget:", IntPtr.Zero);
        ObjC.Send(item, "release");
        ObjC.Send(target, "release");
    }
}
