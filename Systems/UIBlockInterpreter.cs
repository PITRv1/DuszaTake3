using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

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
    private static string[] operatorValues = {"+", "-", "*", "=", "<>", "<", ">", "<=", ">=", "and", "or"};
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

        var codeBlock = new StackPanel
        {
            Background = CreateColorBrush("#7c8323"),
            MinWidth = 250,
            MinHeight = 50,
            Margin = new Thickness(20, 10, 10, 10),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = 5
        };

        codeBlock.DoubleTapped += BlockClicked;

        switch (codeLineArgs[0])
        {
            case "step":
                codeBlock.Classes.Add("StepBlock");
                break;
            case "turn":
                codeBlock.Classes.Add("TurnBlock");
                break;
            case "mine":
                codeBlock.Classes.Add("MineBlock");
                break;
            case "print":
                codeBlock.Classes.Add("PrintBlock");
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
            case "turn":
                codeBlock.Children.Add(CreateTextBlock("step"));
                codeBlock.Children.Add(CreateTextBlock("forward"));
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
                codeBlock.Background = CreateColorBrush("#236d83");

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
                    Console.WriteLine("buhuhu");
                    codeBlock.Children.Add(CreateValueBlock(VALUEBLOCKTYPE.OPERATION, [codeLineArgs[3], codeLineArgs[4], codeLineArgs[5]]));
                } else
                {
                    codeBlock.Children.Add(CreateValueBlock(VALUEBLOCKTYPE.VALUEONLY, [codeLineArgs[3]]));
                }

                return codeBlock;
            case "if":
                codeBlock.Background = CreateColorBrush("#750099");
                codeBlock.Orientation = Avalonia.Layout.Orientation.Vertical;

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
                codeBlock.Background = CreateColorBrush("#750099");
                codeBlock.Orientation = Avalonia.Layout.Orientation.Vertical;

                codeBlock.Children.Add(CreateTextBlock("else"));

                return codeBlock;
            case "while":
                codeBlock.Background = CreateColorBrush("#750099");
                codeBlock.Orientation = Avalonia.Layout.Orientation.Vertical;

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
    public static IBrush? UnselectedBlockCodeBackground;

    private static void BlockClicked(object? sender, TappedEventArgs e)
    {
        try
        {
            if (SelectedCodeBlock != null)
            {
                SelectedCodeBlock.Background = UnselectedBlockCodeBackground;
            }

            SelectedCodeBlock = (StackPanel?)e.Source;
            UnselectedBlockCodeBackground = SelectedCodeBlock?.Background;

            SelectedCodeBlock?.Background = CreateColorBrush(Colors.Pink);
        } catch(Exception) {}
    }


    private static StackPanel CreateValueBlock(VALUEBLOCKTYPE type, string[] args)
    {
        var panel = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = 5,
            Background = CreateColorBrush("#23837b"),
            MinWidth = 100,
            Margin = new Thickness(10)
        };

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
            PlaceholderText = "simpleval",
            Text = text,
            Background = CreateColorBrush(Colors.Black),
            Foreground = CreateColorBrush(Colors.White),
            Height = 30
        };

        return textBox;
    }

    private static TextBlock CreateTextBlock(string text)
    {
        var textBlock = new TextBlock
        {
            Text = text,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };

        return textBlock;
    }

    private static SolidColorBrush CreateColorBrush(Color color)
    {
        return new SolidColorBrush(color);
    }

    private static SolidColorBrush CreateColorBrush(string hex)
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

        switch (classes[0])
        {
            case "StepBlock":
                TextBox stepAmount = (TextBox)stackPanel.Children.First(x => x is TextBox);

                return "step forward "+stepAmount.Text;
            case "TurnBlock":
                TextBox turnAmount = (TextBox)stackPanel.Children.First(x => x is TextBox);

                return "turn by "+turnAmount.Text;
            case "MineBlock":
                return "mine here";
            case "PrintBlock":
                TextBox printArg = (TextBox)stackPanel.Children.First(x => x is TextBox);

                return "print "+printArg.Text;
            case "SetBlock":
                TextBox setArg = (TextBox)stackPanel.Children.First(x => x is TextBox);
                StackPanel valueBlock = (StackPanel)stackPanel.Children.First(x => x.Classes.Contains("ValueBlocks"));

                return $"set {setArg.Text} to {MatchValueBlockToCode(valueBlock)}";
            case "IfBlock":
                StackPanel innerStackPanel = (StackPanel)stackPanel.Children[0];
                TextBox ifArg = (TextBox)innerStackPanel.Children.First(x => x is TextBox);

                return "if "+ifArg.Text;
            case "ElseBlock":
                return "else";
            case "WhileBlock":
                StackPanel innerWhileStackPanel = (StackPanel)stackPanel.Children[0];
                TextBox whileArg = (TextBox)innerWhileStackPanel.Children.First(x => x is TextBox);

                return "while "+whileArg.Text;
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
                return string.IsNullOrEmpty(onlyValue.Text) ? "" : onlyValue.Text;
            case "NotBlock":
            case "IsThereBlock":
                TextBox valueBoxValue = (TextBox)stackPanel.Children.First(x => x is TextBox);

                return $"{(stackPanel.Classes[0] == "NotBlock" ? "not" : "isThere")} "+valueBoxValue.Text;
            case "OperationBlock":
                ComboBox operatorComboBox = (ComboBox)stackPanel.Children.First(x => x is ComboBox);
                List<TextBox> operationInputs = stackPanel.Children.OfType<TextBox>().ToList();

                return $"{operationInputs[0].Text} {operatorValues[operatorComboBox.SelectedIndex]} {operationInputs[1].Text}";
            default:
                return "";
        }
    }
}