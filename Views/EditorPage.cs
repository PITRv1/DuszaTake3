using System;
using System.Buffers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using System.Collections.Generic;
using Avalonia.Media;


namespace DuszaTake3.Views;



public partial class EditorPage : UserControl
{

    private const int GridSize = 15;
    private bool isInitMapLoaded = false;

    public static List<List<string>> currentMap = [];
    private readonly Dictionary<(int, int), Label> _labels = new();

    public EditorPage()
    {
        InitializeComponent();

        PopulateGridMap(Global.MapData);
    }

    private void OnMapChanged(List<List<string>> newMap)
    {
        Dictionary<(int,int), (string, string)> changes = CompareNewToInitMap(newMap);
        if(changes.Count == 0) return;

        foreach(((int,int) key, (string,string) value) in changes)
        {
            if (_labels.TryGetValue(key, out var label))
            
            switch (value.Item1, value.Item2)
            {
                //stepped onto gold (gold square)
                case ("<" or ">" or "^" or "v", "@"):
                    label.Foreground = Brushes.Yellow;
                    break;

                //stepped onto empty (empty square)
                case ("<" or ">" or "^" or "v", "."):
                    label.Foreground = Brushes.Aqua;
                    break;

                //stepped off of gold or empty (robot square)
                case ("@" or ".", "<" or ">" or "^" or "v"):
                    label.Foreground = Brushes.Red;
                    break;
            }
            
            label.Content = value;

        }
    }


    private void PopulateGridMap(List<List<string>> inputMap)
    {
        GameDisplayMap.Children.Clear();
        _labels.Clear();

        var map = inputMap;

        if (map.Count == 0) return;

        int mapRows = Math.Min(map.Count, GridSize);
        int mapCols = Math.Min(map[0].Count, GridSize);

        int rowOffset = (GridSize - mapRows) / 2;
        int colOffset = (GridSize - mapCols) / 2;

        for (int r = 0; r < mapRows; r++)
        {
            for (int c = 0; c < map[r].Count && c < GridSize; c++)
            {
                var label = new Label
                {
                    // Content = map[r][c],
                    Content = map[r][c] switch
                    {
                        "<" or ">" or "^" or "v" => map[r][c],
                        _ => "■"
                    },
                    HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                    VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center
                };

                label.Classes.Add("mapCell");
                Grid.SetRow(label, r + rowOffset);
                Grid.SetColumn(label, c + colOffset);
                GameDisplayMap.Children.Add(label);
                _labels[(r + rowOffset, c + colOffset)] = label;
            }
        }
        isInitMapLoaded = true;
    }

    private Dictionary<(int,int), (string, string)> CompareNewToInitMap(List<List<string>> newMap)
    {
        Dictionary<(int,int), (string, string)> changes = new Dictionary<(int, int), (string, string)>{};

        var map = Global.MapData;

        int mapRows = Math.Min(map.Count, GridSize);
        int mapCols = Math.Min(map[0].Count, GridSize);

        for (int r = 0; r < mapRows; r++)
        {
            for (int c = 0; c < map[r].Count && c < GridSize; c++)
            {
                if (map[r][c] == newMap[r][c])
                {
                    continue;
                }

                // (coordX,coordY) (oldString,NewString)
                changes[(r,c)] = (map[r][c], newMap[r][c]);
            }
        }

        return changes;
    }
}