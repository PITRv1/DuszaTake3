using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Minescript;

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

    [ObservableProperty]
    public partial int StepSpeed {set; get;} = 100;

    [ObservableProperty]
    public partial bool SlowRunEnabled {set; get;} = false;
    

    public ObservableCollection<string> OutputLogs {get; set;} = new();
    public ObservableCollection<StackPanel> CodeBlocks {get; set;} = new();
    public ObservableCollection<StackPanel> CodeLines {get; set;} = new();

    private List<string>? blockCodeAsList = null;
    private List<string> loadedOutput = new();

    private int interpreterCurrentLine = 0;

    public static EditorPageViewModel? editorPageViewModelInstance;
    public EditorPageViewModel()
    {
        editorPageViewModelInstance = this;
        foreach (var item in UIHelper.CodeToSimpleBlockChain(Global.CodeData)) CodeBlocks.Add(item.BlockData);
        LoadCodeToTextView();
    }

    private void LoadCodeToTextView()
    {
        CodeLines.Clear();

        if (blockCodeAsList == null) return;

        foreach (string line in blockCodeAsList)
        {
            var stackPanel = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal
            };

            var codeBlock = new TextBlock
            {
                Text = line,
                FontSize = 15,
                Classes = {"textShadowWhite"},
                FontWeight = FontWeight.Bold
            };

            stackPanel.Children.Add(codeBlock);

            switch (line.Trim().Split(" ")[0])
            {
                case "set": 
                    codeBlock.Foreground = UIHelper.CreateColorBrush("#00304d");
                    break;
                case "if":
                case "else":
                case "while":
                    codeBlock.Foreground = UIHelper.CreateColorBrush("#6810c7");
                    break;
                default:
                    codeBlock.Foreground = UIHelper.CreateColorBrush("#aa5709");
                    break;
            }

            CodeLines.Add(stackPanel);
        }
    }


    private void TraceOutput()
    {
        var outputFilePath = Path.Join(Global.globalOutputPath);

        if (!File.Exists(outputFilePath)) return;

        var data = File.ReadAllLines(outputFilePath);

        for (int i = loadedOutput.Count; i < data.Length; i++)
        {
            Console.WriteLine(i);

            string[] lineArgs = data[i].Split();

            string lastElement = lineArgs[lineArgs.Length-1];

            if (lastElement.StartsWith("E"))
            {
                ShowError(i, lastElement);
                Console.WriteLine("Show error");
            }

            loadedOutput.Add(data[i]);
        }
    }

    private void ShowError(int index, string message)
    {
        var errorBlock = new TextBlock
        {
            Text = message,
            FontSize = 15,
            Classes = {"ErrorText"},
            FontWeight = FontWeight.Bold,
            Foreground = UIHelper.CreateColorBrush(Colors.White),
            Background = UIHelper.CreateColorBrush(Colors.Red)
        };

        CodeLines[index].Children.Add(errorBlock);
    }

    [RelayCommand]
    private async Task RunBlockCode()
    {
        blockCodeAsList = null;

        PushLogMessage("Automatic run started");
        if (SlowRunEnabled) PushLogMessage("Set running speed to "+StepSpeed.ToString()+"ms");

        var blockCodeAsString = SimpleStringChain.TurnChainToString(UIHelper.BlockToCode(CodeBlocks.ToList()));
        blockCodeAsList = blockCodeAsString.Split("\n").ToList();

        LoadCodeToTextView();

        Compiler? compiler = Global.compilerInstance;

        if (compiler == null) return;

        compiler.LoadLines(blockCodeAsList);
        compiler.StartRun();

        PushLogMessage("Loaded program into compiler");

        while (!compiler.Finished) {
            PushLogMessage("Running next step");
            compiler.Step();
            TraceOutput();
            await Task.Delay(SlowRunEnabled ? StepSpeed : 50, default);
        }

        blockCodeAsList = null;
        PushLogMessage("Automatic run finished");
    }

    [RelayCommand]
    private async Task StepRunBlockCode()
    {
        PushLogMessage("Running next step of program");

        Compiler? compiler = Global.compilerInstance;

        if (compiler == null) return;

        if (blockCodeAsList == null)
        {
            PushLogMessage("Loading code into compiler");

            var blockCodeAsString = SimpleStringChain.TurnChainToString(UIHelper.BlockToCode(CodeBlocks.ToList()));
            blockCodeAsList = blockCodeAsString.Split("\n").ToList();

            LoadCodeToTextView();

            compiler.LoadLines(blockCodeAsList);
            compiler.StartRun();
        }

        if (!compiler.Finished)
        {
            compiler.Step();
            TraceOutput();
            return;
        }

        PushLogMessage("Program finished");

        blockCodeAsList = null;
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

        DeselectCodeBlock();
        
    }

    [RelayCommand]
    private void DeselectCodeBlock()
    {
        UIHelper.DeselectCodeBlock();
    }

    [RelayCommand]
    private void PasteSelectedBlockCode()
    {
        if ( UIHelper.CodeBlockToBePasted == null) return;

        var parent = UIHelper.SelectedCodeBlock?.Parent;

        if (parent is StackPanel)
        {
            if (UIHelper.CodeBlockToBePasted == null) return;
            
            var parentAsPanel = (StackPanel)parent;
            parentAsPanel.Children.Insert(parentAsPanel.Children.IndexOf(UIHelper.SelectedCodeBlock), UIHelper.CodeBlockToBePasted);
        } else
        {
            if (UIHelper.CodeBlockToBePasted == null) return;

            CodeBlocks.Insert(CodeBlocks.IndexOf(UIHelper.SelectedCodeBlock), UIHelper.CodeBlockToBePasted);
        }

        UIHelper.CodeBlockToBePasted = null;
        UIHelper.DeselectCodeBlock();
        
    }

    [RelayCommand]
    private void MoveUpSelectedBlock()
    {
        StackPanel? selectedBlock = UIHelper.SelectedCodeBlock;

        if (selectedBlock == null) return;
        if (selectedBlock.Classes.Contains("ValueBlocks")) return;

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
                    var parentIndex = grandParentAsPanel.Children.IndexOf(parent);

                    if (parentIndex != 0)
                    {
                        var elementAboveParentAsPanel = (StackPanel)grandParentAsPanel.Children.ElementAt(parentIndex-1);
                        if (elementAboveParentAsPanel.Classes.Contains("IfBlock"))
                        {
                            parent.Children.Remove(selectedBlock);
                            elementAboveParentAsPanel.Children.Add(selectedBlock);

                            
                            return;
                        }
                    }

                    parent.Children.Remove(selectedBlock);
                    grandParentAsPanel.Children.Insert(grandParentAsPanel.Children.IndexOf(parent), selectedBlock);
                } else
                {
                    parent.Children.Remove(selectedBlock);
                    CodeBlocks.Insert(CodeBlocks.IndexOf(parent), selectedBlock);
                }

                
                return;
            }

            
            var elementAbove = parent.Children.ElementAt(currentIndex-1);
            if (elementAbove is StackPanel)
            {
                var elementAboveAsPanel = (StackPanel)elementAbove;
                if (!elementAboveAsPanel.Classes.Contains("FixNoChild"))
                {
                    parent.Children.Remove(selectedBlock);
                    elementAboveAsPanel.Children.Add(selectedBlock);

                    
                    return;
                }
            }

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
    private void MoveDownSelectedBlock()
    {
        StackPanel? selectedBlock = UIHelper.SelectedCodeBlock;

        if (selectedBlock == null) return;
        if (selectedBlock.Classes.Contains("ValueBlocks")) return;

        if (selectedBlock?.Parent is StackPanel)
        {
            var parent = (StackPanel)selectedBlock.Parent;
            int currentIndex = parent.Children.IndexOf(selectedBlock);


            //  || (currentIndex == 1 && parent.Classes.Contains("FixFirstChild"))
            if (currentIndex == parent.Children.Count-1)
            {
                var grandParent = parent.Parent;
                if (grandParent is StackPanel)
                {
                    var grandParentAsPanel = (StackPanel)grandParent;
                    var parentIndex = grandParentAsPanel.Children.IndexOf(parent);

                    if (parentIndex != grandParentAsPanel.Children.Count-1)
                    {
                        var elementBelowParentAsPanel = (StackPanel)grandParentAsPanel.Children.ElementAt(parentIndex+1);
                        if (elementBelowParentAsPanel.Classes.Contains("ElseBlock"))
                        {
                            parent.Children.Remove(selectedBlock);
                            elementBelowParentAsPanel.Children.Insert(1, selectedBlock);

                            
                            return;
                        }
                        
                    }

                    parent.Children.Remove(selectedBlock);
                    grandParentAsPanel.Children.Insert(grandParentAsPanel.Children.IndexOf(parent)+1, selectedBlock);
                } else
                {
                    parent.Children.Remove(selectedBlock);
                    CodeBlocks.Insert(CodeBlocks.IndexOf(parent)+1, selectedBlock);
                }
                
                return;
            }

            var elementBelow = parent.Children.ElementAt(currentIndex+1);
            if (elementBelow is StackPanel)
            {
                var elementAboveAsPanel = (StackPanel)elementBelow;
                if (!elementAboveAsPanel.Classes.Contains("FixNoChild"))
                {
                    parent.Children.Remove(selectedBlock);
                    elementAboveAsPanel.Children.Insert(1, selectedBlock);
                    
                    
                    return;
                }

            }

            parent.Children.Move(currentIndex, currentIndex+1);
        } else if (selectedBlock?.Parent is ItemsControl)
        {
            int currentIndex = CodeBlocks.IndexOf(selectedBlock);
            if (currentIndex == CodeBlocks.Count-1) return;

            var elementBelow = CodeBlocks.ElementAt(currentIndex+1);
            if (elementBelow is StackPanel)
            {
                if (!elementBelow.Classes.Contains("FixNoChild"))
                {
                    if (elementBelow.Classes.Contains("FixFirstChild"))
                    {
                        CodeBlocks.Remove(selectedBlock);
                        elementBelow.Children.Insert(1, selectedBlock);

                        
                        return;
                    }

                    CodeBlocks.Remove(selectedBlock);
                    elementBelow.Children.Insert(0, selectedBlock);

                    
                    
                    return;
                }
            }

            CodeBlocks.Move(currentIndex, currentIndex+1);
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

    public void PushLogMessage(string message)
    {
        OutputLogs.Add(message);
    }

    [RelayCommand]
    public void RunClearConsole()
    {
        OutputLogs.Clear();
    }
}
