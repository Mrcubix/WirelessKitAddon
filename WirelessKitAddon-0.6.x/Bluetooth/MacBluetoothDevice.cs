using OpenTabletDriver.Plugin.Devices;

namespace WirelessKitAddon.Bluetooth;

/// <summary>
///   The tablet's own Bluetooth HID device.
/// </summary>
internal class MacBluetoothDevice : IDeviceEndpoint
{
    private readonly ulong _registryId;

    public MacBluetoothDevice(ulong registryId)
    {
        _registryId = registryId;
        DevicePath = $"IOHIDDevice:{registryId:x}";
    }

    public int VendorID => BluetoothTabletEndpoint.WACOM_VID;
    public int ProductID => BluetoothTabletEndpoint.BLUETOOTH_PID;
    public int InputReportLength => 32;
    public int OutputReportLength => 0;
    public int FeatureReportLength => 67;
    public string Manufacturer => "Wacom";
    public string ProductName => "PTK-540WL";
    public string FriendlyName => ProductName;
    public string SerialNumber => string.Empty;
    public string DevicePath { get; }
    public bool CanOpen => true;
    public IDictionary<string, string> DeviceAttributes { get; } = new Dictionary<string, string>();

    public IDeviceEndpointStream Open() => new MacHidStream(_registryId);
    public string GetDeviceString(byte index) => string.Empty;

    // Part of IDeviceEndpoint in later versions of OpenTabletDriver, which requires them to be virtual
    public virtual void OpenAndSendFeatureInit(byte[] initData)
    {
        using var stream = Open();
        stream.SetFeature(initData);
    }

    public virtual void OpenAndSendOutputInit(byte[] initData)
    {
        using var stream = Open();
        stream.Write(initData);
    }
}
