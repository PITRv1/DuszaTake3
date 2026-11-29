using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using DuszaTake3.ViewModels;

namespace DuszaTake3.Views;

public partial class HomePage : UserControl
{
    private bool _loadWarningShown;

    public HomePage()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        if (_loadWarningShown || DataContext is not HomePageViewModel { LoadFailed: true }) return;
        if (Global.Window is not { } owner) return;

        if (owner.IsVisible) ShowLoadWarning();
        else owner.Opened += Owner_Opened;
    }

    private void Owner_Opened(object? sender, EventArgs e)
    {
        if (sender is Window owner) owner.Opened -= Owner_Opened;
        ShowLoadWarning();
    }

    private void ShowLoadWarning()
    {
        _loadWarningShown = true;
        Dispatcher.UIThread.Post(async () => await HomePageViewModel.ShowLoadError(), DispatcherPriority.Background);
    }
}