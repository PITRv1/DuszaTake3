using Avalonia.Controls;
using Avalonia.Threading;

namespace DuszaTake3.Views;

// Every popup window behaves the same: it stays on top, takes the focus when it opens, and it dims
// the main window until it is closed. The main window stays unusable while a popup is open, because
// the popups are shown as modal dialogs of it.
public static class PopupHost
{
    // Applies the shared popup look and behaviour to a window.
    public static void Apply(Window popup)
    {
        popup.Title = string.Empty;
        popup.ShowInTaskbar = false;
        popup.Topmost = true;
        popup.CanResize = false;
        popup.CanMinimize = false;
        popup.CanMaximize = false;
        popup.WindowStartupLocation = WindowStartupLocation.CenterOwner;

        popup.Opened += (_, _) => {
            SetOwnerDim(popup.Owner, true);

            // The post waits until the window is really shown, so the focus lands on the popup.
            Dispatcher.UIThread.Post(() => {
                popup.Activate();
                popup.Focus();
            }, DispatcherPriority.Input);
        };

        popup.Closed += (_, _) => SetOwnerDim(popup.Owner, false);
    }

    // Shows the popup as a modal dialog of the main window; without an owner it is a plain window.
    public static void ShowModal(Window popup, Window? owner)
    {
        if (owner == null) {
            popup.Show();
            return;
        }

        _ = popup.ShowDialog(owner);
    }

    // The dimming the config menu uses over the editor, but over the whole main window.
    private static void SetOwnerDim(WindowBase? owner, bool dimmed)
    {
        if (owner is MainWindow mainWindow) mainWindow.SetPopupDim(dimmed);
    }
}
