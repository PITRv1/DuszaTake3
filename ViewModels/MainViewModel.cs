using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using DuszaTake3.Views;

namespace DuszaTake3.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public MainViewModel() {
        mainViewModelInstance = this;

        // Started as "robot.exe input output": the file is already loaded, go straight to the editor.
        if (Global.HasInput) CurrentPage = new EditorPage();
    }

    [ObservableProperty]
    public partial UserControl CurrentPage { get; set; } = new HomePage();

    private static MainViewModel? mainViewModelInstance;

    public static void ChangeToEditor() {
        if (mainViewModelInstance != null)
            mainViewModelInstance.CurrentPage = new EditorPage();
    }

    public static void ChangeToCreator() {
        if (mainViewModelInstance != null)
            mainViewModelInstance.CurrentPage = new InputCreatorPage();
    }

    // Back to the file select page after the loaded file was dropped.
    public static void ChangeToHome() {
        if (mainViewModelInstance != null)
            mainViewModelInstance.CurrentPage = new HomePage();
    }
}