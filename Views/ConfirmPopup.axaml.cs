using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace DuszaTake3.Views;

public partial class ConfirmPopup : Window
{
    public ConfirmPopup() {
        InitializeComponent();
        PopupHost.Apply(this);
    }

    public ConfirmPopup(string message) : this() {
        messageText.Text = message;
    }

    public ConfirmPopup(string message, string confirmText, string cancelText) : this(message) {
        confirmButton.Content = confirmText;
        cancelButton.Content = cancelText;
    }

    public static async Task<bool> Confirm(Window? owner, string message) {
        if (owner == null) return false;

        return await new ConfirmPopup(message).ShowDialog<bool>(owner);
    }

    public static async Task<bool> Confirm(Window? owner, string message, string confirmText, string cancelText) {
        if (owner == null) return false;

        return await new ConfirmPopup(message, confirmText, cancelText).ShowDialog<bool>(owner);
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e) {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        BeginMoveDrag(e);
    }

    private void Yes_Click(object? sender, RoutedEventArgs e) => Close(true);

    private void No_Click(object? sender, RoutedEventArgs e) => Close(false);
}
