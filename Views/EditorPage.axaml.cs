using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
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

    // What is currently drawn on the map (map coordinates, not display coordinates)
    private char[,] _shown = new char[0, 0];
    private BlockDragController? _dragController;

    private int _mapRows, _mapCols, _rowOffset, _colOffset;

    public EditorPage() {
        InitializeComponent();

        // The page owns its view model; without it none of the bindings in the XAML work.
        var viewModel = new EditorPageViewModel();
        DataContext = viewModel;

        _dragController = new BlockDragController(this, DragOverlay, TrashZone);
        AddHandler(InputElement.LostFocusEvent, OnOperandLostFocus, RoutingStrategies.Bubble);

        Compiler? compiler = Global.compilerInstance;
        if (compiler != null) compiler.OnMapChange += OnMapChanged;

        PopulateGridMap(Global.MapData);

        viewModel.OutputLogs.CollectionChanged += OutputScrollDown;
    }

    // An operand that does not follow the grammar (keyword as variable name, "9lives", 101, ...) is not kept.
    private void OnOperandLostFocus(object? sender, RoutedEventArgs e) {
        if (e.Source is TextBox box && box.Classes.Contains("operand") && box.Classes.Contains("invalid")) {
            box.SetCurrentValue(TextBox.TextProperty, "");
        }
    }

    private void OutputScrollDown(object? sender, NotifyCollectionChangedEventArgs e) {
        // wait until the new row has been laid out, otherwise the last line stays hidden
        Dispatcher.UIThread.Post(() => outputScrollViewer.ScrollToEnd(), DispatcherPriority.Background);
    }

    // Called by the compiler whenever the map, the robot or the variables change
    private void OnMapChanged(List<List<char>> newMap, HashSet<(int, int)> visitedCoords, int collectedGoldAmount, Minescript.Robot robot, Dictionary<string, M_Object> variables) {
        if (!isInitMapLoaded) return;

        currentMap = newMap;

        _visited.Clear();
        foreach ((int, int) item in visitedCoords) {
            _visited.Add(item);
        }
        goldAmount = collectedGoldAmount;

        goldDisplay.Content = goldAmount.ToString() + "@";

        RenderMap(newMap);

        LoadVariables(variables);
    }

    private void LoadVariables(Dictionary<string, M_Object> variables) {
        variablesTable.ItemsSource = variables
            .Select(p => new VariableEntry(
                p.Key,
                p.Value.GetObjectType() == M_TYPES.M_BOOLEAN_LIT ? "boolean" : "integer",
                p.Value.ToString()))
            .ToList();
    }

    private void PopulateGridMap(List<List<char>> inputMap) {
        GameDisplayMap.Children.Clear();
        GameDisplayMap.RowDefinitions.Clear();
        GameDisplayMap.ColumnDefinitions.Clear();
        _labels.Clear();
        _visited.Clear();

        for (int i = 0; i < GridSize; i++) {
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

        for (int r = 0; r < displayRows; r++) {
            for (int c = 0; c < displayCols; c++) {
                bool isBorder = r == 0 || c == 0 || r == displayRows - 1 || c == displayCols - 1;

                var label = new Label {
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

    private void RenderMap(List<List<char>> map) {
        var robot = Global.compilerInstance?.GetRobot();
        if (robot == null) return;

        var pos = robot.GetPosition();
        int robotRow = pos.y, robotCol = pos.x;
        char arrow = RotationExtensions.RotationToChar(robot.GetRotation());

        (int dr, int dc) = arrow switch {
            '^' => (-1, 0),
            'v' => (1, 0),
            '<' => (0, -1),
            '>' => (0, 1),
            _ => (0, 0)
        };

        // the sensor: the cell in front of the robot is always visible
        var facing = (robotRow + dr, robotCol + dc);

        for (int r = 0; r < _mapRows && r < map.Count; r++) {
            for (int c = 0; c < _mapCols && c < map[r].Count; c++) {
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

    private static void SetLabel(Label label, char symbol) {
        label.Content = symbol;
        label.Foreground = symbol switch {
            '<' or '>' or '^' or 'v' => Brushes.Red,
            '@' => Brushes.Yellow,
            '.' => Brushes.Aqua,
            _ => Brushes.White
        };
    }

    private void CheckBox_IsCheckedChanged(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        if (manualProtectionCheckBox.IsChecked != true) return;

        manualProtection.IsVisible = false;
        robotControlPanel.IsVisible = !manualProtection.IsVisible;
    }

    private void Check_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        Global.compilerInstance?.ManualIsThere(checkType.SelectedIndex.ToString());
    }

    private void Turn_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        Global.compilerInstance?.ManualTurn(Convert.ToInt32(turnAmount.Value));
    }

    private void Move_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        Global.compilerInstance?.ManualStep(Convert.ToInt32(moveAmount.Value));
    }

    private void Mine_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        Global.compilerInstance?.ManualMine();
    }

    private void Run_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
    }

    private void Num_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e) {
        if (sender is NumericUpDown n && n.Value is null)
            n.Value = n.Minimum;
    }

    // Opens the log file (the second command-line argument) with the system's default program.
    private void Show_Output_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        var vm = DataContext as EditorPageViewModel;

        try {
            string path = Path.GetFullPath(Global.globalOutputPath);

            if (!File.Exists(path)) {
                vm?.PushLogMessage("Output file not found: " + path);
                return;
            }

            if (OperatingSystem.IsWindows())
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            else if (OperatingSystem.IsMacOS())
                Process.Start("open", path);
            else
                Process.Start("xdg-open", path);
        } catch (Exception ex) {
            vm?.PushLogMessage("Could not open the output file: " + ex.Message);
        }
    }
}