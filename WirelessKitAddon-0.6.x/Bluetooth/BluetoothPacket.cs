namespace WirelessKitAddon.Bluetooth;

/// <summary>
///   Bluetooth framing of the PTK-540WL: <br />
///   0x03: report ID, 2 reports of 10 bytes, power status <br />
///   0x04: report ID, 3 reports of 10 bytes, power status <br />
///   Each 10 byte report is identical to those sent over USB, including its own report ID.
/// </summary>
internal static class BluetoothPacket
{
    public const int REPORT_LENGTH = 10;

    private static readonly int[] BATTERY_LEVELS = { 1, 15, 30, 45, 60, 70, 85, 100 };

    public static bool TryUnpack(byte[] packet, Queue<byte[]> reports, out BluetoothBattery battery)
    {
        battery = default;

        if (packet.Length == 0)
            return false;

        var count = packet[0] switch
        {
            0x03 => 2,
            0x04 => 3,
            _ => 0
        };

        var powerIndex = 1 + count * REPORT_LENGTH;

        if (count == 0 || packet.Length <= powerIndex)
            return false;

        for (var start = 1; start < powerIndex; start += REPORT_LENGTH)
            if (packet[start] != 0) // unused slot
                reports.Enqueue(packet[start..(start + REPORT_LENGTH)]);

        var power = packet[powerIndex];
        battery = new BluetoothBattery(BATTERY_LEVELS[power & 0x07], (power & 0x08) != 0);

        return true;
    }
}

internal readonly record struct BluetoothBattery(int Level, bool IsCharging);
