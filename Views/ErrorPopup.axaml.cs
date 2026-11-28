using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace DuszaTake3.Views;

// Warning window for a manual control that could not be carried out.
public partial class ErrorPopup : Window
{
    public bool ResetRequested { get; private set; }

    public ErrorPopup()
    {
        InitializeComponent();
        PopupHost.Apply(this);
    }

    public ErrorPopup(string message, bool manualControl = true, bool allowReset = false) : this()
    {
        messageText.Text = manualControl
            ? "The manual control could not be carried out:\n" + message
            : message;

        resetBtn.IsVisible = allowReset;
    }

    public static async Task Show(Window? owner, string message)
    {
        if (owner == null) return;

        await new ErrorPopup(message, false).ShowDialog(owner);
    }

    // The window has no OS title bar, so its header does the dragging.
    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        BeginMoveDrag(e);
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();

    private void Ok_Click(object? sender, RoutedEventArgs e) => Close();

    private void Reset_Click(object? sender, RoutedEventArgs e)
    {
        ResetRequested = true;
        Close();
    }
}
