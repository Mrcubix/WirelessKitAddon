using System.Runtime.InteropServices;

namespace WirelessKitAddon.Bluetooth;

internal static unsafe class IOKit
{
    private const string Kit = "/System/Library/Frameworks/IOKit.framework/IOKit";
    private const string CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    private const uint Utf8 = 0x08000100;
    private const nint SInt32Type = 3;

    public const int NotPermitted = unchecked((int)0xE00002E2);
    public const int FeatureReport = 2;
    public const int OutputReport = 1;

    [DllImport(Kit)]
    private static extern nint IOServiceMatching([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    [DllImport(Kit)]
    private static extern nint IORegistryEntryIDMatching(ulong id);
    [DllImport(Kit)]
    private static extern int IOServiceGetMatchingServices(uint port, nint matching, out uint iterator);
    [DllImport(Kit)]
    private static extern uint IOServiceGetMatchingService(uint port, nint matching);
    [DllImport(Kit)]
    private static extern uint IOIteratorNext(uint iterator);
    [DllImport(Kit)]
    private static extern int IOObjectRelease(uint obj);
    [DllImport(Kit)]
    private static extern int IORegistryEntryGetRegistryEntryID(uint entry, out ulong id);
    [DllImport(Kit)]
    private static extern nint IOHIDDeviceCreate(nint allocator, uint service);
    [DllImport(Kit)]
    public static extern int IOHIDDeviceOpen(nint device, uint options);
    [DllImport(Kit)]
    public static extern int IOHIDDeviceClose(nint device, uint options);
    [DllImport(Kit)]
    public static extern int IOHIDDeviceSetReport(nint device, int type, nint id, byte* report, nint length);
    [DllImport(Kit)]
    public static extern int IOHIDDeviceGetReport(nint device, int type, nint id, byte* report, ref nint length);
    [DllImport(Kit)]
    public static extern void IOHIDDeviceRegisterInputReportCallback(nint device, byte* buffer, nint length,
        delegate* unmanaged<nint, int, nint, int, uint, byte*, nint, void> callback, nint context);
    [DllImport(Kit)]
    public static extern void IOHIDDeviceRegisterRemovalCallback(nint device,
        delegate* unmanaged<nint, int, nint, void> callback, nint context);
    [DllImport(Kit)]
    public static extern void IOHIDDeviceScheduleWithRunLoop(nint device, nint loop, nint mode);
    [DllImport(Kit)]
    public static extern void IOHIDDeviceUnscheduleFromRunLoop(nint device, nint loop, nint mode);

    [DllImport(CF)]
    public static extern nint CFRunLoopGetCurrent();
    [DllImport(CF)]
    public static extern int CFRunLoopRunInMode(nint mode, double seconds, [MarshalAs(UnmanagedType.U1)] bool returnAfterSourceHandled);
    [DllImport(CF)]
    public static extern void CFRelease(nint obj);
    [DllImport(CF)]
    private static extern nint CFStringCreateWithCString(nint allocator, [MarshalAs(UnmanagedType.LPUTF8Str)] string value, uint encoding);
    [DllImport(CF)]
    private static extern nint CFNumberCreate(nint allocator, nint type, int* value);
    [DllImport(CF)]
    private static extern void CFDictionarySetValue(nint dictionary, nint key, nint value);

    // Never released, lives as long as the process
    public static readonly nint DefaultMode = CFStringCreateWithCString(0, "kCFRunLoopDefaultMode", Utf8);

    /// <summary>
    /// Finds HID devices by registry ID. HidSharp uses registry paths instead, which are the same for
    /// every Bluetooth device on current versions of macOS, and so it is unable to see any of them.
    /// </summary>
    public static List<ulong> FindDevices(int vendorId, int productId)
    {
        var ids = new List<ulong>();
        var matching = IOServiceMatching("IOHIDDevice");
        SetNumber(matching, "VendorID", vendorId);
        SetNumber(matching, "ProductID", productId);

        // Consumes the dictionary
        if (IOServiceGetMatchingServices(0, matching, out var iterator) != 0)
            return ids;

        for (uint service; (service = IOIteratorNext(iterator)) != 0; IOObjectRelease(service))
        {
            if (IORegistryEntryGetRegistryEntryID(service, out var id) == 0)
                ids.Add(id);
        }

        IOObjectRelease(iterator);
        return ids;
    }

    public static nint CreateDevice(ulong id)
    {
        var service = IOServiceGetMatchingService(0, IORegistryEntryIDMatching(id));
        if (service == 0)
            return 0;

        var device = IOHIDDeviceCreate(0, service);
        IOObjectRelease(service);
        return device;
    }

    private static void SetNumber(nint dictionary, string key, int value)
    {
        var cfKey = CFStringCreateWithCString(0, key, Utf8);
        var cfValue = CFNumberCreate(0, SInt32Type, &value);
        CFDictionarySetValue(dictionary, cfKey, cfValue);
        CFRelease(cfKey);
        CFRelease(cfValue);
    }
}
