using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Collections.Specialized;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using DuszaTake3.ViewModels;
using Minescript;

namespace DuszaTake3.Views;

public partial class EditorPage : UserControl
{
    private const int MapMax = 15;
    private const int GridSize = MapMax + 2;

    private bool isInitMapLoaded = false;

    public static List<List<char>> currentMap = [];
    public static int goldAmount = 0;
    private readonly HashSet<(int, int)> _visited = new();

    private readonly Dictionary<(int, int), Label> _labels = new();

    public record VariableEntry(string Name, string Type, string Value);
    public ObservableCollection<VariableEntry> Variables { get; } = new();

    // Map coordinates (not display coordinates) of every square the arrow has stood on
    private char[,] _shown = new char[0, 0];

    private int _mapRows, _mapCols, _rowOffset, _colOffset;

    public EditorPage()
    {
        InitializeComponent();

        Global.compilerInstance?.OnMapChange += OnMapChanged;

        PopulateGridMap(Global.MapData);

        EditorPageViewModel.editorPageViewModelInstance?.OutputLogs.CollectionChanged += OutputScrollDown;
    }

    private void OutputScrollDown(object? sender, NotifyCollectionChangedEventArgs e)
    {
        outputScrollViewer.ScrollToEnd();
    }

    // Call this whenever the map changes
    private void OnMapChanged(List<List<char>> newMap, HashSet<(int, int)> visitedCoords, int collectedGoldAmount, Minescript.Robot robot, Dictionary<string, M_Object> variables)
    {
        if (!isInitMapLoaded) return;

        currentMap = newMap;

        _visited.Clear();
        foreach ((int, int) item in visitedCoords)
        {
            _visited.Add(item);
        }
        goldAmount = collectedGoldAmount;

        goldDisplay.Content = goldAmount.ToString() + "@";

        RenderMap(newMap);

        LoadVariables(variables);
    }

    private void LoadVariables(Dictionary<string, M_Object> variables)
    {
        variablesList.Items.Clear();

        foreach (var pair in variables)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,80,*") };

            var name = new TextBlock { Text = pair.Key };
            var value = new TextBlock { Text = pair.Value.ToString() ?? "" };
            var type = new TextBlock { Text = pair.Value.GetObjectType().ToString() };

            Grid.SetColumn(type, 1);
            Grid.SetColumn(value, 2);

            name.Foreground = UIHelper.CreateColorBrush(Colors.Black);
            value.Foreground = UIHelper.CreateColorBrush(Colors.Black);
            type.Foreground = UIHelper.CreateColorBrush(Colors.Black);

            row.Children.Add(name);
            row.Children.Add(value);
            row.Children.Add(type);

            variablesList.Items.Add(row);
        }
    }

    private void PopulateGridMap(List<List<char>> inputMap)
    {
        GameDisplayMap.Children.Clear();
        GameDisplayMap.RowDefinitions.Clear();
        GameDisplayMap.ColumnDefinitions.Clear();
        _labels.Clear();
        _visited.Clear();

        for (int i = 0; i < GridSize; i++)
        {
            GameDisplayMap.RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star));
            GameDisplayMap.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
        }

        if (inputMap.Count == 0) return;

        _mapRows = Math.Min(inputMap.Count, MapMax);
        _mapCols = Math.Min(inputMap.Max(r => r.Count), MapMax);

        int displayRows = _mapRows + 2;
        int displayCols = _mapCols + 2;

        _rowOffset = (GridSize - displayRows) / 2;
        _colOffset = (GridSize - displayCols) / 2;

        for (int r = 0; r < displayRows; r++)
        {
            for (int c = 0; c < displayCols; c++)
            {
                bool isBorder = r == 0 || c == 0 || r == displayRows - 1 || c == displayCols - 1;

                var label = new Label
                {
                    HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                    VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center
                };
                label.Classes.Add("mapCell");

                SetLabel(label, isBorder ? '□' : '■');

                Grid.SetRow(label, r + _rowOffset);
                Grid.SetColumn(label, c + _colOffset);
                GameDisplayMap.Children.Add(label);
                _labels[(r + _rowOffset, c + _colOffset)] = label;
            }
        }

        _shown = new char[_mapRows, _mapCols];
        for (int r = 0; r < _mapRows; r++)
            for (int c = 0; c < _mapCols; c++)
                _shown[r, c] = '■';

        isInitMapLoaded = true;
        RenderMap(inputMap);
    }

    private void RenderMap(List<List<char>> map)
    {
        var robot = Global.compilerInstance?.GetRobot();
        if (robot == null) return;

        var pos = robot.GetPosition();
        int robotRow = (int)pos.y, robotCol = (int)pos.x;
        char arrow = RotationExtensions.RotationToChar(robot.GetRotation());

        (int dr, int dc) = arrow switch
        {
            '^' => (-1, 0),
            'v' => (1, 0),
            '<' => (0, -1),
            '>' => (0, 1),
            _ => (0, 0)
        };

        var facing = (robotRow + dr, robotCol + dc);

        for (int r = 0; r < _mapRows && r < map.Count; r++)
        {
            for (int c = 0; c < _mapCols && c < map[r].Count; c++)
            {
                bool isRobot = r == robotRow && c == robotCol;

                char want;
                if (isRobot)
                    want = arrow;
                else if (_visited.Contains((r, c)) || facing == (r, c))
                    want = map[r][c];
                else
                    want = '■';

                if (_shown[r, c] == want) continue;
                _shown[r, c] = want;

                SetLabel(_labels[(r + 1 + _rowOffset, c + 1 + _colOffset)], want);
            }
        }
    }

    private static void SetLabel(Label label, char symbol)
    {
        label.Content = symbol;
        label.Foreground = symbol switch
        {
            '<' or '>' or '^' or 'v' => Brushes.Red,
            '@' => Brushes.Yellow,
            '.' => Brushes.Aqua,
            _ => Brushes.White
        };
    }

    private static bool IsArrow((int, int) at)
    {
        return new Vector2(at.Item1, at.Item2) == Global.compilerInstance?.GetRobot().GetPosition();
    }

    // private static (int Row, int Col)? FindArrow(List<List<char>> map)
    // {
    //     for (int r = 0; r < map.Count; r++)
    //         for (int c = 0; c < map[r].Count; c++)
    //             if (IsArrow(map[r][c]))
    //                 return (r, c);

    //     return null;
    // }

    private ((int Row, int Col) Pos, char Symbol)? GetFacingCell(List<List<char>> onMap)
    {
        var map = onMap;

        for (int r = 0; r < map.Count; r++)
        {
            for (int c = 0; c < map[r].Count; c++)
            {
                (int dr, int dc) = map[r][c] switch
                {
                    '^' => (-1, 0),
                    'v' => (1, 0),
                    '<' => (0, -1),
                    '>' => (0, 1),
                    _ => (0, 0)
                };

                if (dr == 0 && dc == 0)
                    continue;

                int nr = r + dr;
                int nc = c + dc;

                if (nr < 0 || nr >= map.Count || nc < 0 || nc >= map[nr].Count)
                    return ((nr, nc), '#');

                return ((nr, nc), map[nr][nc]);
            }
        }

        return null;
    }


    private void resetManualProtection()
    {
        // manualProtection.IsVisible = true;
        // manualProtectionCheckBox.IsChecked = false;

        // robotControlPanel.IsVisible = !manualProtection.IsVisible;
    }

    private void AddNewBlock(object? sender, PointerPressedEventArgs e)
    {
        var classes = (sender as StackPanel)?.Classes;

        if (classes == null) return;
        if (classes.Count == 0) return;

        switch (classes[1])
        {
            case "StepBlock":
                PasteNewCodeBlock(UIHelper.MatchCodeToBlock("step forward simpleval"));
                break;
            case "TurnBlock":
                PasteNewCodeBlock(UIHelper.MatchCodeToBlock("turn by simpleval"));
                break;
            case "MineBlock":
                PasteNewCodeBlock(UIHelper.MatchCodeToBlock("mine here"));
                break;
            case "PrintBlock":
                PasteNewCodeBlock(UIHelper.MatchCodeToBlock("print simpleval"));
                break;
            case "SetBlock":
                StackPanel stackpanel = UIHelper.MatchCodeToBlock("set ident to simpleval");
                var comboBox = new ComboBox
                {
                    Items = { "value", "not", "isThere" }
                };

                UIHelper.operatorValues.ToList().ForEach(x => comboBox.Items.Add(x));
                comboBox.SelectionChanged += CreatedValueBlockValueChanged;

                stackpanel.Children.Remove(stackpanel.Children[3]);
                stackpanel.Children.Add(comboBox);

                PasteNewCodeBlock(stackpanel);
                break;
            case "IfBlock":
                PasteNewCodeBlock(UIHelper.MatchCodeToBlock("if simpleval"));
                break;
            case "ElseBlock":
                PasteNewCodeBlock(UIHelper.MatchCodeToBlock("else"));
                break;
            case "WhileBlock":
                PasteNewCodeBlock(UIHelper.MatchCodeToBlock("while simpleval"));
                break;
            default:
                break;
        }
    }

    private void PasteNewCodeBlock(StackPanel stackPanel)
    {
        UIHelper.CodeBlockToBePasted = stackPanel;
        UIHelper.SpawnHighlighter();
    }

    private void CreatedValueBlockValueChanged(object? sender, SelectionChangedEventArgs e)
    {
        ComboBox? comboBox = (ComboBox?)sender;

        if (comboBox == null) return;

        StackPanel? parent = (StackPanel?)comboBox.Parent;

        if (parent == null) return;

        string selectedValue = comboBox.SelectedItem == null ? "simpleval" : (string)comboBox.SelectedItem;

        switch (selectedValue)
        {
            case "not":
                parent.Children.Remove(comboBox);
                parent.Children.Add(UIHelper.CreateValueBlock(VALUEBLOCKTYPE.NOT, ["simpleval"]));
                break;
            case "isThere":
                parent.Children.Remove(comboBox);
                parent.Children.Add(UIHelper.CreateValueBlock(VALUEBLOCKTYPE.ISTHERE, ["simpleval"]));
                break;
            case "value":
                parent.Children.Remove(comboBox);
                parent.Children.Add(UIHelper.CreateValueBlock(VALUEBLOCKTYPE.VALUEONLY, ["simpleval"]));
                break;
            default:
                parent.Children.Remove(comboBox);
                parent.Children.Add(UIHelper.CreateValueBlock(VALUEBLOCKTYPE.OPERATION, ["simpleval", selectedValue, "simpleval"]));
                break;
        }
    }

    private void CheckBox_IsCheckedChanged(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (manualProtectionCheckBox.IsChecked != true) return;

        manualProtection.IsVisible = false;
        robotControlPanel.IsVisible = !manualProtection.IsVisible;
    }

    private void Check_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
       bool? result = Global.compilerInstance?.IsThere(checkType.SelectedIndex.ToString());
       
       if (result==null) return;
       EditorPageViewModel.editorPageViewModelInstance?.PushLogMessage(result.ToString());

    }

    private void Turn_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Global.compilerInstance?.ManualTurn(Convert.ToInt32(turnAmount.Value));
    }

    private void Move_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Global.compilerInstance?.ManualStep(Convert.ToInt32(moveAmount.Value));
    }

    private void Mine_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Global.compilerInstance?.ManualMine();
    }

    private void Run_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        resetManualProtection();
    }

    private void Num_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        if (sender is NumericUpDown n && n.Value is null)
            n.Value = n.Minimum;
    }

    async private void Show_Output_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        string fullPath = Path.Combine(AppContext.BaseDirectory, Global.globalOutputPath);

        var startInfoForProcess = new ProcessStartInfo
        {
            FileName = fullPath,
            Arguments = $"/select,\"{fullPath}\"",
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        Process currentProjectProcess = new Process { StartInfo = startInfoForProcess };

        try {
            currentProjectProcess.Start(); 
            if (currentProjectProcess == null) return;

            var stdoutTask = currentProjectProcess.StandardOutput.ReadToEndAsync();
            var stderrTask = currentProjectProcess.StandardError.ReadToEndAsync();
            await currentProjectProcess.WaitForExitAsync();

            var stderr = await stderrTask;
            var stdout = await stdoutTask;


        }
        catch (Exception ex) { }
    }
    
}