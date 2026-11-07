using System;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.LogicalTree;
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
    public partial bool BlockViewVisibility {set; get;} = true;

    [ObservableProperty]
    public partial string CodeViewCode {set; get;} = "";


    public ObservableCollection<string> OutputLogs {get; set;} = new();
    public ObservableCollection<StackPanel> CodeBlocks {get; set;} = new();


    public EditorPageViewModel()
    {
        foreach (string line in Global.CodeData) CodeViewCode += "\n"+line;
        foreach (var item in UIHelper.CodeToBlock(Global.CodeData)) CodeBlocks.Add(item.BlockData);
    }

    [RelayCommand]
    private void DeleteSelectedBlock()
    {
        StackPanel? selectedBlock = UIHelper.SelectedCodeBlock;

        if (selectedBlock?.Parent is StackPanel)
        {
            var parent = (StackPanel)selectedBlock.Parent;
            parent.Children.Remove(selectedBlock);
        } else if (selectedBlock?.Parent is ItemsControl)
        {
            CodeBlocks.Remove(selectedBlock);
        }
    }

    [RelayCommand]
    private void MoveSelectedBlock()
    {
        StackPanel? selectedBlock = UIHelper.SelectedCodeBlock;

        if (selectedBlock?.Parent is StackPanel)
        {
            var parent = (StackPanel)selectedBlock.Parent;
            int currentIndex = parent.Children.IndexOf(selectedBlock);

            if (currentIndex == 0 || (currentIndex == 1 && parent.Classes.Contains("FixFirstChild")))
            {
                var grandParent = parent.Parent;

                if (grandParent is StackPanel)
                {
                    var grandParentAsPanel = (StackPanel)grandParent;

                    parent.Children.Remove(selectedBlock);
                    grandParentAsPanel.Children.Insert(grandParentAsPanel.Children.IndexOf(parent), selectedBlock);
                } else
                {
                    parent.Children.Remove(selectedBlock);
                    CodeBlocks.Insert(CodeBlocks.IndexOf(parent), selectedBlock);
                }
                return;
            }

            if (currentIndex == parent.Children.Count-1)
            {
                var elementAbove = parent.Children.ElementAt(currentIndex-1);

                if (elementAbove is StackPanel)
                {
                    var elementAboveAsPanel = (StackPanel)elementAbove;

                    if (!elementAboveAsPanel.Classes.Contains("FixNoChild"))
                    {
                        
                    }
                    return;
                }
            }


            // do same shit like when 0 or 1

            parent.Children.Move(currentIndex, currentIndex-1);
        } else if (selectedBlock?.Parent is ItemsControl)
        {
            int currentIndex = CodeBlocks.IndexOf(selectedBlock);

            if (currentIndex == 0) return;

            var elementAbove = CodeBlocks.ElementAt(currentIndex-1);


            if (elementAbove is StackPanel)
            {
                if (!elementAbove.Classes.Contains("FixNoChild"))
                {
                    CodeBlocks.Remove(selectedBlock);
                    elementAbove.Children.Add(selectedBlock);

                    return;
                }
            }

            CodeBlocks.Move(currentIndex, currentIndex-1);
        }
    }


    [RelayCommand]
    private void ShowOrHideCodeView(string yesOrNo)
    {
        if (yesOrNo == "yes") {
            CodeViewVisibility = true;
            BlockViewVisibility = false;
        }
        else {
            CodeViewVisibility = false;
            BlockViewVisibility = true;
        }
    }

    [RelayCommand]
    private void HideOrShowMenu(string menuName)
    {
        PushLogMessage("lol");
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

    private void PushLogMessage(string message)
    {
        OutputLogs.Add(message);
    }
}
