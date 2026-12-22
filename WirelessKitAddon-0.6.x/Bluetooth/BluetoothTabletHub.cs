using OpenTabletDriver;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Devices;

namespace WirelessKitAddon.Bluetooth;

/// <summary>
///   Provides OpenTabletDriver with the supported tablets that are connected over Bluetooth.
/// </summary>
internal class BluetoothTabletHub : IDeviceHub
{
    private const int FIRST_SCAN_DELAY = 1000;
    private const int SCAN_INTERVAL = 2000;

    // Tools are recreated whenever settings are applied, including after each detection.
    // Reconnecting the hub would trigger another detection, so it has to outlive them.
    private static BluetoothTabletHub? _instance;

    private readonly object _sync = new();
    private Timer? _timer;
    private IDeviceEndpoint[] _endpoints = Array.Empty<IDeviceEndpoint>();

    public event EventHandler<DevicesChangedEventArgs>? DevicesChanged;

    public IEnumerable<IDeviceEndpoint> GetDevices() => _endpoints;

    public static void Connect(IDriver? driver)
    {
        if (_instance != null || !OperatingSystem.IsMacOS() || driver is not Driver _driver)
            return;

        _instance = new BluetoothTabletHub();
        _driver.CompositeDeviceHub.ConnectDeviceHub(_instance);

        // Let the settings being applied settle first, as finding a tablet starts a detection
        _instance._timer = new Timer(_ => _instance.Scan(), null, FIRST_SCAN_DELAY, SCAN_INTERVAL);
    }

    private void Scan()
    {
        try
        {
            lock (_sync)
            {
                var current = IOKit.FindDevices(BluetoothTabletEndpoint.WACOM_VID, BluetoothTabletEndpoint.BLUETOOTH_PID)
                                   .Select(id => (IDeviceEndpoint)new BluetoothTabletEndpoint(new MacBluetoothDevice(id)))
                                   .ToArray();

                var changes = new DevicesChangedEventArgs(_endpoints, current);

                if (!changes.Changes.Any())
                    return;

                _endpoints = current;
                DevicesChanged?.Invoke(this, changes);
            }
        }
        catch (Exception ex) // Would otherwise take down the whole daemon
        {
            Log.Exception(ex);
        }
    }
}
