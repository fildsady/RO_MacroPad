using System.Windows;
using System.Windows.Controls;

namespace RO_MacroPad;

public partial class EditStepDialog : Window
{
    public MacroStep Result { get; private set; } = new();

    public EditStepDialog(MacroStep step)
    {
        InitializeComponent();
        cmbType.SelectedIndex = (int)step.Type - 1;
        if (cmbType.SelectedIndex < 0) cmbType.SelectedIndex = 0;
        txtP1.Text = step.Param1.ToString();
        txtP2.Text = step.Param2.ToString();
        txtP3.Text = step.Param3.ToString();
        txtDelay.Text = step.DelayMs.ToString();
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        if (cmbType.SelectedItem is ComboBoxItem item && item.Tag is string tag)
            Result.Type = (StepType)int.Parse(tag);
        byte.TryParse(txtP1.Text, out var p1); Result.Param1 = p1;
        byte.TryParse(txtP2.Text, out var p2); Result.Param2 = p2;
        sbyte.TryParse(txtP3.Text, out var p3); Result.Param3 = p3;
        ushort.TryParse(txtDelay.Text, out var d); Result.DelayMs = d;
        DialogResult = true;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
