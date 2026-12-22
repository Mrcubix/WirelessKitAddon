using OpenTabletDriver.Plugin.Devices;

namespace WirelessKitAddon.Bluetooth;

/// <summary>
///   Presents a tablet connected over Bluetooth as its USB counterpart, so that the configuration
///   and report parser built into OpenTabletDriver can be used as is.
/// </summary>
internal class BluetoothTabletEndpoint : IDeviceEndpoint
{
    public const int WACOM_VID = 1386;
    public const int USB_PID = 188;
    public const int BLUETOOTH_PID = 189;

    private readonly IDeviceEndpoint _device;

    public BluetoothTabletEndpoint(IDeviceEndpoint device)
    {
        _device = device;
        DevicePath = device.DevicePath + "#WirelessKitAddon";
    }

    /// <summary>
    ///   Raised from the reading thread when the battery level or charging status changes.
    /// </summary>
    public event Action<BluetoothBattery>? BatteryChanged;

    public BluetoothBattery? Battery { get; private set; }

    public int VendorID => WACOM_VID;
    public int ProductID => USB_PID;
    public int InputReportLength => BluetoothPacket.REPORT_LENGTH;
    public int OutputReportLength => _device.OutputReportLength;
    public int FeatureReportLength => _device.FeatureReportLength;
    public string Manufacturer => _device.Manufacturer;
    public string ProductName => _device.ProductName;
    public string FriendlyName => $"{_device.FriendlyName} (Bluetooth)";
    public string SerialNumber => _device.SerialNumber;
    public string DevicePath { get; }
    public bool CanOpen => _device.CanOpen;
    public IDictionary<string, string> DeviceAttributes => _device.DeviceAttributes;

    public IDeviceEndpointStream Open() => new Stream(this, _device.Open());
    public string GetDeviceString(byte index) => _device.GetDeviceString(index);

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

    private void UpdateBattery(BluetoothBattery battery)
    {
        if (Battery == battery)
            return;

        Battery = battery;
        BatteryChanged?.Invoke(battery);
    }

    private sealed class Stream : IDeviceEndpointStream
    {
        private readonly BluetoothTabletEndpoint _endpoint;
        private readonly IDeviceEndpointStream _stream;
        private readonly Queue<byte[]> _reports = new();

        public Stream(BluetoothTabletEndpoint endpoint, IDeviceEndpointStream stream)
        {
            _endpoint = endpoint;
            _stream = stream;
        }

        public byte[] Read()
        {
            while (_reports.Count == 0)
                if (BluetoothPacket.TryUnpack(_stream.Read(), _reports, out var battery))
                    _endpoint.UpdateBattery(battery);

            return _reports.Dequeue();
        }

        public void Write(byte[] buffer) => _stream.Write(buffer);
        public void GetFeature(byte[] buffer) => _stream.GetFeature(buffer);

        public void SetFeature(byte[] buffer)
        {
            // Tablet mode is enabled by a different report over Bluetooth
            if (buffer.Length == 2 && buffer[0] == 0x02 && buffer[1] == 0x02)
                buffer = new byte[] { 0x03, 0x00 };

            _stream.SetFeature(buffer);
        }

        public void Dispose() => _stream.Dispose();
    }
}
