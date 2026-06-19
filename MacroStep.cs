namespace RO_MacroPad;

public enum StepType : byte
{
    None = 0,
    KeyPress = 1,
    KeyRelease = 2,
    MouseClick = 3,
    MouseDoubleClick = 4,
    MouseMove = 5,
    Delay = 6
}

public class MacroStep
{
    public StepType Type { get; set; }
    public byte Param1 { get; set; }
    public byte Param2 { get; set; }
    public sbyte Param3 { get; set; }
    public ushort DelayMs { get; set; }

    public string Description => Type switch
    {
        StepType.KeyPress => $"Key Press: {KeyName(Param2)} (mod: 0x{Param1:X2})",
        StepType.KeyRelease => "Key Release",
        StepType.MouseClick => $"Mouse Click: btn={Param1}",
        StepType.MouseDoubleClick => $"Mouse Double Click: btn={Param1}",
        StepType.MouseMove => $"Mouse Move: X={Param2} Y={Param3}",
        StepType.Delay => $"Delay: {DelayMs}ms",
        _ => "None"
    };

    public static string KeyName(byte keycode) => keycode switch
    {
        >= 0x3A and <= 0x45 => $"F{keycode - 0x3A + 1}",
        >= 0x04 and <= 0x1D => $"{(char)('A' + keycode - 0x04)}",
        _ => $"0x{keycode:X2}"
    };
}

public class MacroConfig
{
    public byte TriggerPin { get; set; }
    public byte Mode { get; set; }
    public ushort RepeatDelayMs { get; set; }
    public List<MacroStep> Steps { get; set; } = [];

    public string ModeName => Mode switch { 0 => "One-shot", 1 => "Hold-repeat", 2 => "Toggle", _ => "?" };
}
