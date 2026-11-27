using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace DuszaTake3.Views;

public partial class MainWindow : Window
{
    private bool _closeConfirmed;

    public MainWindow()
    {
        InitializeComponent();
        Global.Window = this;
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        if (e.ClickCount == 2)
            ToggleMaximize();
        else
            BeginMoveDrag(e);
    }

    private void Minimize_Click(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void Maximize_Click(object? sender, RoutedEventArgs e) =>
        ToggleMaximize();

    private void Close_Click(object? sender, RoutedEventArgs e) =>
        Close();

    protected override void OnClosing(WindowClosingEventArgs e) {
        base.OnClosing(e);

        if (_closeConfirmed) return;

        e.Cancel = true;
        ConfirmClose();
    }

    private async void ConfirmClose() {
        if (!await ConfirmPopup.Confirm(this, "Do you really want to close the application?")) return;

        _closeConfirmed = true;
        Close();
    }

    // A popup window dims the main window while it is open.
    public void SetPopupDim(bool dimmed) =>
        PopupDim.IsVisible = dimmed;

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

        // Swap the icon: restore (E923) vs maximize (E922)
        MaxButton.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }
}