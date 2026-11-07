using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DuszaTake3;

public static class UIInterpreter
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

    public static ItemsControl MatchCodeToBlock(string codeLine)
    {
        string[] codeLineArray = codeLine.Trim().Split();

        var codeBlock = new ItemsControl
        {
            Background = CreateColorBrush("#006dac"),
            MinWidth = 250,
            MinHeight = 50,
            Margin = new Thickness(20, 10, 10, 10),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left
        };

        var codeBlockText = new TextBlock
        {
            Text = string.Join(" ", codeLine)
        };

        codeBlock.Items.Add(codeBlockText);

        switch (codeLineArray[0])
        {
            case "step":
            case "turn":
            case "mine":
            case "print":
            case "set":
                codeBlock.Background = CreateColorBrush("#7c8323");
                return codeBlock;
            case "if":
            case "else":
            case "while":
                codeBlock.Background = CreateColorBrush("#750099");
                return codeBlock;
            default:
                return codeBlock;
        }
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