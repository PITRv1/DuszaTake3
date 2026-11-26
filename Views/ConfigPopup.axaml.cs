using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DuszaTake3.ViewModels;

namespace DuszaTake3.Views;

// Power configuration window: the same sliders, warning strip and buttons the config menu had,
// bound to the editor's view model so the save state keeps working.
public partial class ConfigPopup : Window
{
    public ConfigPopup()
    {
        InitializeComponent();
        PopupHost.Apply(this);
    }

    public ConfigPopup(EditorPageViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    // The window has no OS title bar, so its header does the dragging.
    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        BeginMoveDrag(e);
    }

    private void Back_Click(object? sender, RoutedEventArgs e) => Close();
}
