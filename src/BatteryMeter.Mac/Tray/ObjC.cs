using System.Runtime.InteropServices;

namespace BatteryMeter.Mac.Tray;

/// <summary>
/// Just enough of the Objective-C runtime to drive AppKit from C#. Pointers, NSIntegers and BOOLs all travel in
/// a 64-bit integer register on arm64 and x86_64, so one IntPtr-shaped <c>objc_msgSend</c> covers them.
/// </summary>
internal static class ObjC
{
    const string Lib = "/usr/lib/libobjc.A.dylib";

    public static IntPtr Class(string name) => objc_getClass(name);

    public static IntPtr Selector(string name) => sel_registerName(name);

    public static IntPtr Send(IntPtr receiver, string selector) => Send(receiver, Selector(selector));

    public static IntPtr Send(IntPtr receiver, string selector, IntPtr arg) => Send(receiver, Selector(selector), arg);

    public static IntPtr Send(IntPtr receiver, string selector, IntPtr arg1, IntPtr arg2) => Send(receiver, Selector(selector), arg1, arg2);

    public static IntPtr Send(IntPtr receiver, string selector, IntPtr arg1, IntPtr arg2, IntPtr arg3) => Send(receiver, Selector(selector), arg1, arg2, arg3);

    /// <summary>An autoreleased NSString.</summary>
    public static IntPtr String(string value)
    {
        var utf8 = Marshal.StringToCoTaskMemUTF8(value);
        try
        {
            return Send(Class("NSString"), "stringWithUTF8String:", utf8);
        }
        finally
        {
            Marshal.FreeCoTaskMem(utf8);
        }
    }

    /// <summary>Drains what AppKit autoreleases inside, which matters outside the run loop's own pools.</summary>
    public static AutoreleasePool Pool() => new(objc_autoreleasePoolPush());

    internal readonly struct AutoreleasePool(IntPtr token) : IDisposable
    {
        public void Dispose() => objc_autoreleasePoolPop(token);
    }

    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct Size(double Width, double Height);

    [DllImport(Lib)]
    static extern IntPtr objc_getClass(string name);

    [DllImport(Lib)]
    static extern IntPtr sel_registerName(string name);

    [DllImport(Lib)]
    public static extern IntPtr objc_allocateClassPair(IntPtr superclass, string name, nuint extraBytes);

    [DllImport(Lib)]
    public static extern void objc_registerClassPair(IntPtr cls);

    [DllImport(Lib)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool class_addMethod(IntPtr cls, IntPtr selector, IntPtr implementation, string types);

    [DllImport(Lib)]
    static extern IntPtr objc_autoreleasePoolPush();

    [DllImport(Lib)]
    static extern void objc_autoreleasePoolPop(IntPtr token);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    static extern IntPtr Send(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr arg);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr arg1, IntPtr arg2);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr arg1, IntPtr arg2, IntPtr arg3);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr SendDouble(IntPtr receiver, IntPtr selector, double arg);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern double SendReturningDouble(IntPtr receiver, IntPtr selector, double arg);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern void SendSize(IntPtr receiver, IntPtr selector, Size arg);
}
