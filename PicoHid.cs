using HidSharp;

namespace RO_MacroPad;

public class PicoHid : IDisposable
{
    private const int VID = 0x2E8A;
    private const int PID = 0x4010;
    private HidStream? _stream;

    public bool IsConnected => _stream != null;
    public string? DeviceName { get; private set; }

    public bool Connect()
    {
        var devices = DeviceList.Local.GetHidDevices(VID, PID);
        // Find the vendor interface (usage page 0xFF00)
        foreach (var dev in devices)
        {
            try
            {
                var rd = dev.GetReportDescriptor();
                foreach (var item in rd.DeviceItems)
                {
                    foreach (var usage in item.Usages.GetAllValues())
                    {
                        if ((usage >> 16) == 0xFF00)
                        {
                            _stream = dev.Open();
                            _stream.ReadTimeout = 3000;
                            _stream.WriteTimeout = 2000;
                            DeviceName = dev.GetProductName();
                            return true;
                        }
                    }
                }
            }
            catch { }
        }
        return false;
    }

    public void Disconnect()
    {
        try { _stream?.Close(); } catch { }
        _stream = null;
        DeviceName = null;
    }

    private byte[]? Send(byte[] data)
    {
        if (_stream == null) return null;
        var outBuf = new byte[65];
        outBuf[0] = 0x00;
        Array.Copy(data, 0, outBuf, 1, Math.Min(data.Length, 64));
        _stream.Write(outBuf);
        var inBuf = _stream.Read();
        if (inBuf.Length > 1)
        {
            var result = new byte[inBuf.Length - 1];
            Array.Copy(inBuf, 1, result, 0, result.Length);
            return result;
        }
        return null;
    }

    public MacroConfig? ReadMacro(int index)
    {
        var cmd = new byte[64];
        cmd[0] = 0x11; // GET_MACRO
        cmd[1] = (byte)index;
        var resp = Send(cmd);
        if (resp == null || resp[0] != 0x20) return null;

        var mc = new MacroConfig
        {
            TriggerPin = resp[2],
            Mode = resp[3],
            RepeatDelayMs = (ushort)(resp[4] << 8 | resp[5])
        };
        int count = resp[6];
        for (int i = 0; i < count; i++)
        {
            int off = 7 + i * 6;
            if (off + 5 >= resp.Length) break;
            mc.Steps.Add(new MacroStep
            {
                Type = (StepType)resp[off],
                Param1 = resp[off + 1],
                Param2 = resp[off + 2],
                Param3 = (sbyte)resp[off + 3],
                DelayMs = (ushort)(resp[off + 4] << 8 | resp[off + 5])
            });
        }
        return mc;
    }

    public bool WriteMacro(int index, MacroConfig mc)
    {
        var cmd = new byte[64];
        cmd[0] = 0x10; // SAVE_MACRO
        cmd[1] = (byte)index;
        cmd[2] = mc.TriggerPin;
        cmd[3] = mc.Mode;
        cmd[4] = (byte)(mc.RepeatDelayMs >> 8);
        cmd[5] = (byte)(mc.RepeatDelayMs & 0xFF);
        cmd[6] = (byte)mc.Steps.Count;
        for (int i = 0; i < mc.Steps.Count; i++)
        {
            int off = 7 + i * 6;
            if (off + 5 >= 64) break;
            cmd[off] = (byte)mc.Steps[i].Type;
            cmd[off + 1] = mc.Steps[i].Param1;
            cmd[off + 2] = mc.Steps[i].Param2;
            cmd[off + 3] = (byte)mc.Steps[i].Param3;
            cmd[off + 4] = (byte)(mc.Steps[i].DelayMs >> 8);
            cmd[off + 5] = (byte)(mc.Steps[i].DelayMs & 0xFF);
        }
        var resp = Send(cmd);
        return resp != null && resp[0] == 0x01;
    }

    public bool SaveToFlash()
    {
        var cmd = new byte[64];
        cmd[0] = 0x12; // SAVE_FLASH
        var resp = Send(cmd);
        return resp != null && resp[0] == 0x01;
    }

    public void Dispose() => Disconnect();
}
