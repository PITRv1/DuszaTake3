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
    public static List<SimpleBlockChain> CodeToBlock(string[] code)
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
            case "turn":
            case "mine":
            case "print":
            case "set":
                codeBlock.Classes.Add("FixNoChild");
                break;
            case "if":
            case "else":
            case "while":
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
            case "while":
                codeBlock.Background = CreateColorBrush("#750099");
                codeBlock.Orientation = Avalonia.Layout.Orientation.Vertical;

                codeBlock.Children.Add(CreateTextBlock(codeLineArgs[0]));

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


    public static StackPanel CreateValueBlock(VALUEBLOCKTYPE type, string[] args)
    {
        var panel = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = 5,
            Background = CreateColorBrush("#23837b"),
            MinWidth = 100,
            Margin = new Thickness(10)
        };
        panel.Classes.Add("ValueBlocks");

        var simpleVal1 = CreateSimpleValInput(args.Length > 0 ? args[0] : "");


        switch(type)
        {
            case VALUEBLOCKTYPE.VALUEONLY:
                panel.Children.Add(simpleVal1);

                return panel;
            case VALUEBLOCKTYPE.OPERATION:
                var operationComboBox = new ComboBox();
                string[] operatorValues = {"+", "-", "*", "=", "<>", "<", ">", "<=", ">=", "and", "or"};
                operatorValues.ToList().ForEach(x => operationComboBox.Items.Add(x));

                operationComboBox.SelectedIndex = args.Length > 1 ? operatorValues.IndexOf(args[1]) : 0;


                panel.Children.Add(simpleVal1);
                panel.Children.Add(operationComboBox);
                panel.Children.Add(CreateSimpleValInput(args.Length > 2 ? args[2] : ""));

                return panel;
            case VALUEBLOCKTYPE.ISTHERE:
            case VALUEBLOCKTYPE.NOT:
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
}