using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DuszaTake3;

public static class UIInterpreter
{
    public static List<ItemsControl> CodeToBlock(string[] code)
    {
        List<ItemsControl> codeBlocks = new();

        foreach (string line in code)
        {
            codeBlocks.Add(MatchCodeToBlock(line.Split(' ')));
        }

        return codeBlocks;
    }

    private static ItemsControl MatchCodeToBlock(string[] codeLine)
    {
        var codeBlock = new ItemsControl
        {
            Background = CreateColorBrush(Colors.Black),
            MinWidth = 250,
            MinHeight = 50,
            Margin = new Thickness(10),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left
        };

        Console.WriteLine(codeLine[0]);

        switch (codeLine[0])
        {
            case "set":
                codeBlock.Background = CreateColorBrush(Colors.Yellow);
                return codeBlock;
            default:
                return codeBlock;
        }
    }

    private static SolidColorBrush CreateColorBrush(Color color)
    {
        return new SolidColorBrush(color);
    }
}