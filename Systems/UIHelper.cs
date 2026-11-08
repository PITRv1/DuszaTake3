using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using DuszaTake3.ViewModels;
using Microsoft.VisualBasic;

namespace DuszaTake3;

public enum VALUEBLOCKTYPE
{
    VALUEONLY,
    OPERATION,
    NOT,
    ISTHERE
}

public static class UIHelper
{
    public static string[] operatorValues {get; private set;} = {"+", "-", "*", "=", "<>", "<", ">", "<=", ">=", "and", "or"};
    public static List<SimpleBlockChain> CodeToSimpleBlockChain(string[] code)
    {
        List<SimpleBlockChain> blockChainList = new();
        List<SimpleBlockChain> CodeBlockHierarchyList = new();

        foreach (string currentLine in code)
        {
            int hierarchyNumber = 0;

            foreach (string currentWord in currentLine.Replace("    ", " ").Split()) if (currentWord == "") hierarchyNumber += 1;

            var currentBlock = new SimpleBlockChain(currentLine, hierarchyNumber);

            blockChainList.Add(currentBlock);
        }


        for (int i = 0; i < blockChainList.Count; i++)
        {
            var currentElement = blockChainList[i];

            if (currentElement.HierarchyNumber == 0)
            {
                CodeBlockHierarchyList.Add(currentElement);
                continue;
            }

            var parent = blockChainList.FindLast(x => blockChainList.IndexOf(x) < i && x.HierarchyNumber == currentElement.HierarchyNumber-1);

            parent?.AddChild(currentElement);
        }

        return CodeBlockHierarchyList;
    }

    public static StackPanel MatchCodeToBlock(string codeLine)
    {
        string[] codeLineArgs = codeLine.Trim().Split();

        var codeBlock = new StackPanel();
        codeBlock.Classes.Add("CodeBlock");

        codeBlock.Tapped += BlockClicked;

        switch (codeLineArgs[0])
        {
            case "step":
                codeBlock.Classes.Add("StepBlock");
                codeBlock.Classes.Add("FixNoChild");
                break;
            case "turn":
                codeBlock.Classes.Add("TurnBlock");
                codeBlock.Classes.Add("FixNoChild");
                break;
            case "mine":
                codeBlock.Classes.Add("MineBlock");
                codeBlock.Classes.Add("FixNoChild");
                break;
            case "print":
                codeBlock.Classes.Add("PrintBlock");
                codeBlock.Classes.Add("FixNoChild");
                break;
            case "set":
                codeBlock.Classes.Add("SetBlock");
                codeBlock.Classes.Add("FixNoChild");
                break;
            case "if":
                codeBlock.Classes.Add("IfBlock");
                codeBlock.Classes.Add("FixFirstChild");
                break;
            case "else":
                codeBlock.Classes.Add("ElseBlock");
                codeBlock.Classes.Add("FixFirstChild");
                break;
            case "while":
                codeBlock.Classes.Add("WhileBlock");
                codeBlock.Classes.Add("FixFirstChild");
                break;
        }

        switch (codeLineArgs[0])
        {
            case "step":
                codeBlock.Children.Add(CreateTextBlock("step"));
                codeBlock.Children.Add(CreateTextBlock("forward"));
                codeBlock.Children.Add(CreateSimpleValInput(codeLineArgs[2]));
                return codeBlock;
            case "turn":
                codeBlock.Children.Add(CreateTextBlock("turn"));
                codeBlock.Children.Add(CreateTextBlock("by"));
                codeBlock.Children.Add(CreateSimpleValInput(codeLineArgs[2]));
                return codeBlock;
            case "mine":
                codeBlock.Children.Add(CreateTextBlock("mine here"));
                return codeBlock;
            case "print":
                codeBlock.Children.Add(CreateTextBlock("print"));
                codeBlock.Children.Add(CreateSimpleValInput(codeLineArgs[1]));

                return codeBlock;
            case "set":
                codeBlock.Children.Add(CreateTextBlock("set"));
                codeBlock.Children.Add(CreateSimpleValInput(codeLineArgs[1]));
                codeBlock.Children.Add(CreateTextBlock("to"));

                if (codeLineArgs[3] == "isThere")
                {
                    codeBlock.Children.Add(CreateValueBlock(VALUEBLOCKTYPE.ISTHERE, [codeLineArgs[4]]));
                } else if (codeLineArgs[3] == "not")
                {
                    codeBlock.Children.Add(CreateValueBlock(VALUEBLOCKTYPE.NOT, [codeLineArgs[4]]));
                } else if (codeLineArgs.Length == 6)
                {
                    codeBlock.Children.Add(CreateValueBlock(VALUEBLOCKTYPE.OPERATION, [codeLineArgs[3], codeLineArgs[4], codeLineArgs[5]]));
                } else
                {
                    codeBlock.Children.Add(CreateValueBlock(VALUEBLOCKTYPE.VALUEONLY, [codeLineArgs[3]]));
                }

                return codeBlock;
            case "if":
                var stackPanel = new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    Spacing = 10
                };

                stackPanel.Children.Add(CreateTextBlock("if"));
                stackPanel.Children.Add(CreateSimpleValInput(codeLineArgs[1]));

                codeBlock.Children.Add(stackPanel);

                return codeBlock;

            case "else":
                var elseStackPanel = new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    Spacing = 10
                };

                elseStackPanel.Children.Add(CreateTextBlock("else"));
                codeBlock.Children.Add(elseStackPanel);

                return codeBlock;
            case "while":
                var whileStackPanel = new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    Spacing = 10
                };


                whileStackPanel.Children.Add(CreateTextBlock("while"));
                whileStackPanel.Children.Add(CreateSimpleValInput(codeLineArgs[1]));

                codeBlock.Children.Add(whileStackPanel);

                return codeBlock;
            default:
                return codeBlock;
        }

    }

    public static StackPanel? SelectedCodeBlock;
    public static StackPanel? CodeBlockToBePasted;
    public static IBrush? UnselectedBlockCodeBackground;
    private static IEffect? _normalEffect; 

    private static void BlockClicked(object? sender, TappedEventArgs e)
    {
        try
        {
            DeselectCodeBlock();

            StackPanel? block = null;
            var current = e.Source as StyledElement;

            while (current != null)
            {
                if (current is StackPanel sp && sp.Classes.Contains("CodeBlock"))
                {
                    block = sp;
                    break;
                }
                current = current.Parent;
            }

            if (block is null) return;

            SelectedCodeBlock = block;

            _normalEffect = SelectedCodeBlock.Effect;
            SelectedCodeBlock.Effect = new DropShadowEffect
            {
                Color = Colors.White,
                BlurRadius = 22,
                OffsetX = 0,
                OffsetY = 0,
                Opacity = 11
            };
        }
        catch (Exception) { }
    }

    public static void DeselectCodeBlock()
    {
        if (SelectedCodeBlock != null)
        {
            SelectedCodeBlock.Effect = _normalEffect;
            _normalEffect = null;

            if (SelectedCodeBlock.Classes.Contains("Highlighter"))
            {
                var parent = SelectedCodeBlock.Parent;

                if (parent is StackPanel parentAsPanel)
                {
                    parentAsPanel.Children.Remove(SelectedCodeBlock);
                }
                else
                {
                    var editorInstance = EditorPageViewModel.editorPageViewModelInstance;
                    editorInstance?.CodeBlocks.Remove(SelectedCodeBlock);
                }
            }

            SelectedCodeBlock = null;
        }
    }

    private static IBrush? GetBrush(string key)
    {
        if (Application.Current?.TryFindResource(key, Application.Current.ActualThemeVariant, out var res) == true)
            return res as IBrush;
        return null;
    }

    public static void SpawnHighlighter()
    {
        var editorInstance = EditorPageViewModel.editorPageViewModelInstance;
        var stackPanel = new StackPanel
        {
            Height = 30,
            Effect = new DropShadowEffect
            {
                OffsetX = 0,
                OffsetY = 2,
                BlurRadius = 6,
                Color = Colors.Black,
                Opacity = 0.5
            }
        };

       var border = new Border
        {
            Height = 26,
            Margin = new Thickness(2),
            CornerRadius = new CornerRadius(5),
            BorderBrush = CreateColorBrush(Colors.White),
            BorderThickness = new Thickness(1),

            Background = GetBrush("GlassAqua") ?? CreateColorBrush(Colors.Aqua)
        };

        stackPanel.Children.Add(border);
        stackPanel.Classes.Add("Highlighter");

        if (SelectedCodeBlock == null)
        {
            editorInstance?.CodeBlocks.Insert(0, stackPanel);
            SelectedCodeBlock = stackPanel;
            return;
        }

        if (SelectedCodeBlock.Classes.Contains("IfBlock") || SelectedCodeBlock.Classes.Contains("ElseBlock"))
        {
            SelectedCodeBlock.Children.Insert(1, stackPanel);
        } else
        {
            var parent = SelectedCodeBlock.Parent;

            if (parent is StackPanel)
            {
                var parentAsPanel = (StackPanel)parent;
                parentAsPanel.Children.Insert(parentAsPanel.Children.IndexOf(SelectedCodeBlock), stackPanel);
            } else
            {
                editorInstance?.CodeBlocks.Insert(editorInstance.CodeBlocks.IndexOf(SelectedCodeBlock), stackPanel);
            }
        }



        DeselectCodeBlock();

        SelectedCodeBlock = stackPanel;
    }

    public static StackPanel CreateValueBlock(VALUEBLOCKTYPE type, string[] args)
    {
        var panel = new StackPanel();

        var simpleVal1 = CreateSimpleValInput(args.Length > 0 ? args[0] : "");

        switch(type)
        {
            case VALUEBLOCKTYPE.VALUEONLY:
                panel.Classes.Add("ValueOnlyBlock");
                panel.Classes.Add("ValueBlocks");

                panel.Children.Add(simpleVal1);


                return panel;
            case VALUEBLOCKTYPE.OPERATION:
                panel.Classes.Add("OperationBlock");
                panel.Classes.Add("ValueBlocks");

                var operationComboBox = new ComboBox();
                operatorValues.ToList().ForEach(x => operationComboBox.Items.Add(x));

                operationComboBox.SelectedIndex = args.Length > 1 ? operatorValues.IndexOf(args[1]) : 0;


                panel.Children.Add(simpleVal1);
                panel.Children.Add(operationComboBox);
                panel.Children.Add(CreateSimpleValInput(args.Length > 2 ? args[2] : ""));

                return panel;
            case VALUEBLOCKTYPE.ISTHERE:
            case VALUEBLOCKTYPE.NOT:
                panel.Classes.Add(type == VALUEBLOCKTYPE.NOT ? "NotBlock" : "IsThereBlock");
                panel.Classes.Add("ValueBlocks");

                panel.Children.Add(CreateTextBlock(type == VALUEBLOCKTYPE.NOT ? "Not" : "IsThere"));
                panel.Children.Add(simpleVal1);

                return panel;
            default:
                return panel;
        }
    }

    private static TextBox CreateSimpleValInput(string text)
    {
        var textBox = new TextBox
        {
            Text = text
        };

        return textBox;
    }

    private static TextBlock CreateTextBlock(string text)
    {
        var textBlock = new TextBlock
        {
            Text = text
        };

        return textBlock;
    }

    public static SolidColorBrush CreateColorBrush(Color color)
    {
        return new SolidColorBrush(color);
    }

    public static SolidColorBrush CreateColorBrush(string hex)
    {
        return new SolidColorBrush(Color.Parse(hex));
    }

    public static SimpleStringChain BlockToCode(List<StackPanel> CodeBlocks)
    {

        SimpleStringChain parent = new("", -1);

        foreach (var item in CodeBlocks)
        {
            parent.AddChild(TurnBlockToCodeRecursive(item));
        }

        return parent;
    }

    private static SimpleStringChain TurnBlockToCodeRecursive(StackPanel stackPanel)
    {
        var stackPanels = GetBlocksOfBlock(stackPanel);

        if (stackPanels.Count == 0)
        {
            return new SimpleStringChain(MatchBlockToCode(stackPanel));
        }

        var parent = new SimpleStringChain(MatchBlockToCode(stackPanel));

        foreach (var item in stackPanels)
        {
            parent.AddChild(TurnBlockToCodeRecursive(item));
        }

        return parent;
    }

    private static List<StackPanel> GetBlocksOfBlock(StackPanel stackPanel)
    {
        return stackPanel.Children.OfType<StackPanel>().Where(x => x.Classes.Count > 0).ToList();
    }

    private static string MatchBlockToCode(StackPanel stackPanel)
    {
        List<string> classes = stackPanel.Classes.ToList();

        classes.Remove("FixFirstChild");
        classes.Remove("FixNoChild");
        classes.Remove("CodeBlock");

        switch (classes[0])
        {
            case "StepBlock":
                TextBox stepAmount = (TextBox)stackPanel.Children.First(x => x is TextBox);

                return $"step forward {(string.IsNullOrEmpty(stepAmount.Text) ? "null" : stepAmount.Text)}";
            case "TurnBlock":
                TextBox turnAmount = (TextBox)stackPanel.Children.First(x => x is TextBox);

                return $"turn by {(string.IsNullOrEmpty(turnAmount.Text) ? "null" : turnAmount.Text)}";
            case "MineBlock":
                return "mine here";
            case "PrintBlock":
                TextBox printArg = (TextBox)stackPanel.Children.First(x => x is TextBox);

                return $"print {(string.IsNullOrEmpty(printArg.Text) ? "null" : printArg.Text)}";
            case "SetBlock":
                TextBox setArg = (TextBox)stackPanel.Children.First(x => x is TextBox);
                StackPanel valueBlock = (StackPanel)stackPanel.Children.First(x => x.Classes.Contains("ValueBlocks"));

                string text = "";

                if (string.IsNullOrEmpty(setArg.Text))
                {
                    text = "null";
                } else
                {
                    string[] nums = {"0", "1", "2", "3", "4", "5", "6", "7", "8", "9"};
                    if (Global.compilerInstance.Keywords.Contains(setArg.Text) || nums.ToList().Contains(setArg.Text[0].ToString()))
                    {
                        text = "ident";
                    }
                }

                return $"set {(text)} to {MatchValueBlockToCode(valueBlock)}";
            case "IfBlock":
                StackPanel innerStackPanel = (StackPanel)stackPanel.Children[0];
                TextBox ifArg = (TextBox)innerStackPanel.Children.First(x => x is TextBox);

                return $"if {(string.IsNullOrEmpty(ifArg.Text) ? "null" : ifArg.Text)}";
            case "ElseBlock":
                return "else";
            case "WhileBlock":
                StackPanel innerWhileStackPanel = (StackPanel)stackPanel.Children[0];
                TextBox whileArg = (TextBox)innerWhileStackPanel.Children.First(x => x is TextBox);

                return $"while {(string.IsNullOrEmpty(whileArg.Text) ? "null" : whileArg.Text)}";
            default:
                return "";
        }
    }

    private static string MatchValueBlockToCode(StackPanel stackPanel)
    {
        switch(stackPanel.Classes[0])
        {
            case "ValueOnlyBlock":
                TextBox onlyValue = (TextBox)stackPanel.Children.First(x => x is TextBox);
                return string.IsNullOrEmpty(onlyValue.Text) ? "null" : onlyValue.Text;
            case "NotBlock":
            case "IsThereBlock":
                TextBox valueBoxValue = (TextBox)stackPanel.Children.First(x => x is TextBox);

                return $"{(stackPanel.Classes[0] == "NotBlock" ? "not" : "isThere")} "+valueBoxValue.Text;
            case "OperationBlock":
                ComboBox operatorComboBox = (ComboBox)stackPanel.Children.First(x => x is ComboBox);
                List<TextBox> operationInputs = stackPanel.Children.OfType<TextBox>().ToList();

                return $"{(string.IsNullOrEmpty(operationInputs[0].Text) ? "null" : operationInputs[0].Text)} {operatorValues[operatorComboBox.SelectedIndex]} {(string.IsNullOrEmpty(operationInputs[1].Text) ? "null" : operationInputs[1].Text)}";
            default:
                return "null";
        }
    }
}