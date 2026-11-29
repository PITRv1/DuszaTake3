using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace DuszaTake3.Views;

public enum EditorStartChoice
{
    None,
    SelectFile,
    EmptyFile
}

public partial class EditorStartPopup : Window
{
    public EditorStartPopup() {
        InitializeComponent();
        PopupHost.Apply(this);
    }

    public static async Task<EditorStartChoice> Show(Window? owner) {
        if (owner == null) return EditorStartChoice.None;

        return await new EditorStartPopup().ShowDialog<EditorStartChoice>(owner);
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e) {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        BeginMoveDrag(e);
    }

    private void SelectFile_Click(object? sender, RoutedEventArgs e) => Close(EditorStartChoice.SelectFile);

    private void EmptyFile_Click(object? sender, RoutedEventArgs e) => Close(EditorStartChoice.EmptyFile);

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(EditorStartChoice.None);
}
