using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using DuszaTake3.Views;

namespace DuszaTake3.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public MainViewModel()
    {
        mainViewModelInstance = this;
        if (failedToSwitch) ChangeToEditor();
    }

    [ObservableProperty]
    public partial UserControl CurrentPage { get; set; } = new HomePage();

    private static MainViewModel? mainViewModelInstance;
    private static bool failedToSwitch = false;

    public static void ChangeToEditor()
    {
        if (mainViewModelInstance == null) failedToSwitch = true;
        mainViewModelInstance?.CurrentPage = new EditorPage();
    }
}
