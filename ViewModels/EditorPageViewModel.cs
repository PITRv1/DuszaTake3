using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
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
    // private List<string> loadedOutput = new();
    private int loadedOutputCount = 0;
    private void SyncLogPosition() => loadedOutputCount = Global.compilerInstance?.LogLines.ToList().Count ?? 0;
    private int interpreterCurrentLine = -1;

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
        if (Global.compilerInstance == null) return;

        CodeViewVisibility = true;
        BlockViewVisibility = false;

        var data = Global.compilerInstance.LogLines.ToList();

        for (int i = loadedOutputCount; i < data.Count; i++)
        {
            loadedOutputCount = i + 1;
            if (data[i] == "EOR" || string.IsNullOrEmpty(data[i]))
            {
                continue;
            }

            string[] lineArgs = data[i].Split();

            string lastElement = lineArgs[lineArgs.Length-1];

            if (data[i].StartsWith("L"))
            {
                ShowError(CodeLines.Count-1, lastElement);
                continue;
            }

            int lineNumber = int.Parse(lineArgs[0]);

            ShowCurrentLine(lineNumber);

            if (lastElement.StartsWith("E_"))
            {
                ShowError(lineNumber, lastElement);
            }
        }
    }

    private void ShowCurrentLine(int index)
    {
        try
        {
            if (blockCodeAsList == null)return;

            if (interpreterCurrentLine > -1 || index >= CodeLines.Count)
            {
                CodeLines[interpreterCurrentLine].Background = UIHelper.CreateColorBrush(Colors.Transparent);
            }

            CodeLines[index-1].Background = UIHelper.CreateColorBrush("#99ffcc");
            interpreterCurrentLine = index-1;
        } catch(Exception) {};
    }

    private void ResetCurrentLineColor()
    {
        if (interpreterCurrentLine == -1) return;
        CodeLines[interpreterCurrentLine].Background = UIHelper.CreateColorBrush(Colors.Transparent);
        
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

        if (index >= CodeLines.Count)
        {
            CodeLines.Last().Children.Add(errorBlock);
        } else
        {
            if (Global.compilerInstance == null) return;

            CodeLines[index-1].Children.Add(errorBlock);
        }
    }

    [RelayCommand]
    private async Task RunBlockCode()
    {
        blockCodeAsList = null;

        PushLogMessage("Automatic run started");
        if (SlowRunEnabled) PushLogMessage("Set running speed to "+StepSpeed.ToString()+"ms");

        var blockCodeAsString = SimpleStringChain.TurnChainToString(UIHelper.BlockToCode(CodeBlocks.ToList())).Trim();
        blockCodeAsList = blockCodeAsString.Split("\n").ToList();

        LoadCodeToTextView();

        Compiler? compiler = Global.compilerInstance;

        if (compiler == null) return;

        compiler.LoadLines(blockCodeAsList);
        compiler.StartRun();
        SyncLogPosition();

        PushLogMessage("Loaded program into compiler");

        while (!compiler.Finished) {
            if (!compiler.Finished) PushLogMessage("Running next step"); // race condition sussy baaka
            compiler.Step();
            if (!SlowRunEnabled) TraceOutput();
            await Task.Delay(SlowRunEnabled ? StepSpeed : 50, default);
        }

        blockCodeAsList = null;
        interpreterCurrentLine = -1;

        loadedOutputCount = 0;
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
            loadedOutputCount = 0;
            blockCodeAsList = null;
            interpreterCurrentLine = -1;
            ResetCurrentLineColor();

            PushLogMessage("Loading code into compiler");

            var blockCodeAsString = SimpleStringChain.TurnChainToString(UIHelper.BlockToCode(CodeBlocks.ToList())).Trim();
            blockCodeAsList = blockCodeAsString.Split("\n").ToList();

            LoadCodeToTextView();
            compiler.LoadLines(blockCodeAsList);
            compiler.StartRun();
            SyncLogPosition();
        }

        if (!compiler.Finished)
        {
            compiler.Step();
            if (!SlowRunEnabled) TraceOutput();
            return;
        }

        PushLogMessage("Program finished");
        loadedOutputCount = 0;
        blockCodeAsList = null;
        interpreterCurrentLine = -1;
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

    private const int MaxNesting = 3;
    private static readonly string[] ControlClasses = { "IfBlock", "ElseBlock", "WhileBlock" };

    private static bool IsControlBlock(StackPanel panel) => ControlClasses.Any(c => panel.Classes.Contains(c));


    private static int DepthAbove(StyledElement? element)
    {
        int depth = 0;
        while (element != null)
        {
            if (element is StackPanel sp && IsControlBlock(sp)) depth++;
            element = element.Parent;
        }
        return depth;
    }


    private static int DepthBelow(StackPanel block)
    {
        int deepestChild = block.Children
            .OfType<StackPanel>()
            .Select(DepthBelow)
            .DefaultIfEmpty(0)
            .Max();

        return deepestChild + (IsControlBlock(block) ? 1 : 0);
    }

    private static bool CanNestInto(StackPanel target, StackPanel block) => DepthAbove(target) + DepthBelow(block) <= MaxNesting;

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
                        if (elementAboveParentAsPanel.Classes.Contains("IfBlock")
                            && CanNestInto(elementAboveParentAsPanel, selectedBlock))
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
                if (!elementAboveAsPanel.Classes.Contains("FixNoChild")
                    && CanNestInto(elementAboveAsPanel, selectedBlock))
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
                if (!elementAbove.Classes.Contains("FixNoChild")
                    && CanNestInto(elementAbove, selectedBlock))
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
                        if (elementBelowParentAsPanel.Classes.Contains("ElseBlock")
                            && CanNestInto(elementBelowParentAsPanel, selectedBlock))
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
                if (!elementAboveAsPanel.Classes.Contains("FixNoChild")
                    && CanNestInto(elementAboveAsPanel, selectedBlock))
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
                if (!elementBelow.Classes.Contains("FixNoChild")
                    && CanNestInto(elementBelow, selectedBlock))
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

            blockCodeAsList?.Clear();

            var blockCodeAsString = SimpleStringChain.TurnChainToString(UIHelper.BlockToCode(CodeBlocks.ToList())).Trim();
            blockCodeAsList = blockCodeAsString.Split("\n").ToList();

            LoadCodeToTextView();
            SyncLogPosition();
            interpreterCurrentLine = -1;
        }
        else {
            CodeViewVisibility = false;
            BlockViewVisibility = true;
        }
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
