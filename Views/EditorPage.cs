using System;
using System.Buffers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using System.Collections.Generic;


namespace DuszaTake3.Views;

public partial class EditorPage : UserControl
{

    public static List<List<string>> currentMap = [];

    public EditorPage()
    {
        InitializeComponent();

        currentMap = ReadInitialMap(Global.inputData);
    }


    public void OnMapChanged(List<List<string>> newMap)
    {
        


    }

    private List<List<string>> ReadInitialMap(string[] inputData)
    {
        string[] mapDimensions = inputData[0].Split(" ");
        int mapX = Convert.ToInt32(mapDimensions[0]);
        int mapY = Convert.ToInt32(mapDimensions[1]);

        List<List<string>> map = [];

        for(int i = 1; i < mapY + 1; i++)
        {
            List<string> line = [];

            for(int j = 0; j < mapX; j++)
            {
                line.Add(inputData[i][j].ToString());
            }   
            map.Add(line);
        }

        return map;
    }
}