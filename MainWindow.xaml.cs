using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using ModernWpf;

namespace RO_MacroPad;

public class StepItem
{
    public int Index { get; set; }
    public MacroStep Step { get; set; } = new();
}

public partial class MainWindow : Window
{
    private readonly PicoHid _hid = new();
    private readonly ObservableCollection<StepItem> _steps = [];

    public MainWindow()
    {
        InitializeComponent();
        lvSteps.ItemsSource = _steps;
        cmbMacro.SelectedIndex = 0;
    }

    private void BtnConnect_Click(object sender, RoutedEventArgs e)
    {
        if (_hid.IsConnected)
        {
            _hid.Disconnect();
            btnConnect.Content = "Connect";
            btnRead.IsEnabled = btnWrite.IsEnabled = btnFlash.IsEnabled = false;
            txtStatus.Text = "Disconnected";
            txtStatus.Foreground = System.Windows.Media.Brushes.Gray;
            Log("Disconnected");
            return;
        }

        if (_hid.Connect())
        {
            btnConnect.Content = "Disconnect";
            btnRead.IsEnabled = btnWrite.IsEnabled = btnFlash.IsEnabled = true;
            txtStatus.Text = $"Connected: {_hid.DeviceName}";
            txtStatus.Foreground = System.Windows.Media.Brushes.Green;
            Log($"Connected: {_hid.DeviceName}");
            ReadCurrentMacro();
        }
        else
        {
            Log("Device not found (VID=2E8A, PID=4010)");
        }
    }

    private void CmbMacro_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_hid.IsConnected) ReadCurrentMacro();
    }

    private void ReadCurrentMacro()
    {
        int idx = cmbMacro.SelectedIndex;
        if (idx < 0) return;

        try
        {
            var mc = _hid.ReadMacro(idx);
            if (mc == null) { Log($"Failed to read macro {idx}"); return; }

            txtPin.Text = mc.TriggerPin.ToString();
            cmbMode.SelectedIndex = mc.Mode;
            txtRepeat.Text = mc.RepeatDelayMs.ToString();
            LoadSteps(mc.Steps);
            Log($"Read macro {idx}: {mc.Steps.Count} steps, pin=GP{mc.TriggerPin}, mode={mc.ModeName}");
        }
        catch (Exception ex) { Log($"Error: {ex.Message}"); }
    }

    private void LoadSteps(List<MacroStep> steps)
    {
        _steps.Clear();
        for (int i = 0; i < steps.Count; i++)
            _steps.Add(new StepItem { Index = i + 1, Step = steps[i] });
    }

    private MacroConfig BuildMacroConfig()
    {
        var mc = new MacroConfig
        {
            TriggerPin = byte.TryParse(txtPin.Text, out var p) ? p : (byte)20,
            Mode = (byte)cmbMode.SelectedIndex,
            RepeatDelayMs = ushort.TryParse(txtRepeat.Text, out var r) ? r : (ushort)200,
        };
        foreach (var si in _steps)
            mc.Steps.Add(si.Step);
        return mc;
    }

    private void BtnRead_Click(object sender, RoutedEventArgs e) => ReadCurrentMacro();

    private void BtnWrite_Click(object sender, RoutedEventArgs e)
    {
        int idx = cmbMacro.SelectedIndex;
        if (idx < 0) return;
        try
        {
            var mc = BuildMacroConfig();
            if (_hid.WriteMacro(idx, mc))
                Log($"Written macro {idx}: {mc.Steps.Count} steps");
            else
                Log("Write failed");
        }
        catch (Exception ex) { Log($"Error: {ex.Message}"); }
    }

    private void BtnFlash_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_hid.SaveToFlash())
                Log("All macros saved to flash — survives power off");
            else
                Log("Flash save failed");
        }
        catch (Exception ex) { Log($"Error: {ex.Message}"); }
    }

    private void BtnAddStep_Click(object sender, RoutedEventArgs e)
    {
        if (_steps.Count >= 16) { Log("Max 16 steps"); return; }
        var step = new MacroStep { Type = StepType.KeyPress, Param2 = 0x3A, DelayMs = 50 };
        _steps.Add(new StepItem { Index = _steps.Count + 1, Step = step });
    }

    private void BtnRemoveStep_Click(object sender, RoutedEventArgs e)
    {
        if (lvSteps.SelectedItem is StepItem si)
        {
            _steps.Remove(si);
            ReIndex();
        }
    }

    private void BtnEditStep_Click(object sender, RoutedEventArgs e)
    {
        if (lvSteps.SelectedItem is not StepItem si) return;

        var dlg = new EditStepDialog(si.Step) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            si.Step = dlg.Result;
            int idx = _steps.IndexOf(si);
            _steps[idx] = new StepItem { Index = idx + 1, Step = si.Step };
        }
    }

    private void ReIndex()
    {
        for (int i = 0; i < _steps.Count; i++)
            _steps[i] = new StepItem { Index = i + 1, Step = _steps[i].Step };
    }

    // Quick presets
    private void QuickF1Spam_Click(object sender, RoutedEventArgs e)
    {
        txtPin.Text = "20"; cmbMode.SelectedIndex = 1; txtRepeat.Text = "200";
        LoadSteps([
            new() { Type = StepType.KeyPress, Param2 = 0x3A, DelayMs = 0 },
            new() { Type = StepType.KeyRelease, DelayMs = 50 }
        ]);
        Log("Loaded preset: F1 Spam (hold-repeat 200ms)");
    }

    private void QuickSkillCombo_Click(object sender, RoutedEventArgs e)
    {
        txtPin.Text = "21"; cmbMode.SelectedIndex = 0; txtRepeat.Text = "0";
        LoadSteps([
            new() { Type = StepType.KeyPress, Param2 = 0x3B, DelayMs = 0 },
            new() { Type = StepType.KeyRelease, DelayMs = 150 },
            new() { Type = StepType.MouseClick, Param1 = 1, DelayMs = 200 },
            new() { Type = StepType.Delay, DelayMs = 200 },
            new() { Type = StepType.MouseMove, Param3 = -4, DelayMs = 50 },
            new() { Type = StepType.MouseDoubleClick, Param1 = 1, DelayMs = 70 }
        ]);
        Log("Loaded preset: F2 → Click → Move -4Y → DblClick");
    }

    private void QuickPotion_Click(object sender, RoutedEventArgs e)
    {
        txtPin.Text = "22"; cmbMode.SelectedIndex = 1; txtRepeat.Text = "500";
        LoadSteps([
            new() { Type = StepType.KeyPress, Param2 = 0x42, DelayMs = 0 },
            new() { Type = StepType.KeyRelease, DelayMs = 50 }
        ]);
        Log("Loaded preset: Potion F9 Spam (hold-repeat 500ms)");
    }

    private void CmbTheme_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (cmbTheme.SelectedIndex == 0)
            ThemeManager.Current.ApplicationTheme = null;
        else if (cmbTheme.SelectedIndex == 1)
            ThemeManager.Current.ApplicationTheme = ApplicationTheme.Light;
        else
            ThemeManager.Current.ApplicationTheme = ApplicationTheme.Dark;
    }

    private void Log(string msg)
    {
        txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}\r\n");
        txtLog.ScrollToEnd();
    }
}
