using System;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DuszaTake3.ViewModels;

public partial class EditorPageViewModel : ViewModelBase
{
    const int MENUMAXSIZE = 250;
    const int MENUMINSIZE = 50;

    [ObservableProperty]
    public partial bool BlockMenuVisibility {set; get;} = true;

    [ObservableProperty]
    public partial int BlockMenuWidth {set; get;} = MENUMAXSIZE;


    [ObservableProperty]
    public partial bool OutputMenuVisibility {set; get;} = true;

    [ObservableProperty]
    public partial int OutputMenuHeight {set; get;} = MENUMAXSIZE;


    [ObservableProperty]
    public partial bool RobotMenuVisibility {set; get;} = true;

    [ObservableProperty]
    public partial int RobotMenuWidth {set; get;} = MENUMAXSIZE;

    [ObservableProperty]
    public partial bool CodeViewVisibility {set; get;} = false;

    [ObservableProperty]
    public partial string CodeViewCode {set; get;} = "";

    [RelayCommand]
    private void ShowOrHideCodeView(string yesOrNo)
    {
        if (yesOrNo == "yes") CodeViewVisibility = true;
        else CodeViewVisibility = false;
    }

    [RelayCommand]
    private void HideOrShowMenu(string menuName)
    {
        switch (menuName)
        {
            case "block":
                BlockMenuVisibility = !BlockMenuVisibility;
                BlockMenuWidth = BlockMenuVisibility ? MENUMAXSIZE : MENUMINSIZE;
                break;
            case "output":
                OutputMenuVisibility = !OutputMenuVisibility;
                OutputMenuHeight = OutputMenuVisibility ? MENUMAXSIZE : MENUMINSIZE;
                break;
            case "robot":
                RobotMenuVisibility = !RobotMenuVisibility;
                RobotMenuWidth = RobotMenuVisibility ? MENUMAXSIZE : MENUMINSIZE;
                break;
        }
    }
}
