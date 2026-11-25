using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using DuszaTake3.ViewModels;
using Minescript;

namespace DuszaTake3.Views;

public partial class EditorPage : UserControl
{
    private const int MapMax = 15;
    private const int GridSize = MapMax + 2;

    // Placeholder icon for every map tile.
    private static readonly Bitmap TileIcon =
        new(AssetLoader.Open(new Uri("avares://DuszaTake3/Assets/Images/eyeOpen.png")));

    private bool isInitMapLoaded = false;

    public static List<List<char>> currentMap = [];
    public static int goldAmount = 0;
    private readonly HashSet<(int, int)> _visited = new();

    private readonly Dictionary<(int, int), MapCell> _cells = new();
    private bool _syncingDrill;

    private sealed class MapCell(Border box, Image icon)
    {
        public Border Box { get; } = box;
        public Image Icon { get; } = icon;
        public string? TileClass { get; set; }
    }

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
        RefreshRobotStats(Global.compilerInstance?.GetRobot());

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

        RefreshRobotStats(robot);

        RenderMap(newMap);

        LoadVariables(variables);
    }

    // Battery charge, the drill in use with what is left of it, and the gold collected.
    private void RefreshRobotStats(Minescript.Robot? robot) {
        goldDisplay.Text = goldAmount.ToString() + "@";

        if (robot == null) {
            batteryDisplay.Text = "-";
            drillDisplay.Text = "-";
            return;
        }

        batteryDisplay.Text = robot.GetBattery().ToString();

        var drill = robot.GetCurrentDrill();
        drillDisplay.Text = drill == null
            ? "-"
            : robot.GetCurrentDrillName() + " " + (int)Math.Round(drill.RemainingPercent) + "%";

        if (drillType.SelectedIndex != robot.GetCurrentDrillIndex()) {
            _syncingDrill = true;
            drillType.SelectedIndex = robot.GetCurrentDrillIndex();
            _syncingDrill = false;
        }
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
        _cells.Clear();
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

                var icon = new Image {
                    Source = TileIcon,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(1),
                    IsVisible = false
                };

                var box = new Border { Child = icon };
                box.Classes.Add("mapCell");

                var cell = new MapCell(box, icon);
                SetCell(cell, isBorder ? '□' : '■');

                Grid.SetRow(box, r + _rowOffset);
                Grid.SetColumn(box, c + _colOffset);
                GameDisplayMap.Children.Add(box);
                _cells[(r + _rowOffset, c + _colOffset)] = cell;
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

                SetCell(_cells[(r + 1 + _rowOffset, c + 1 + _colOffset)], want);
            }
        }
    }

    // Every tile is a glass plaque with an icon on it; the tile class picks the colours.
    private static void SetCell(MapCell cell, char symbol) {
        bool isRobot = symbol is '<' or '>' or '^' or 'v';

        string tile = symbol switch {
            '□' => "frame",
            '■' => "unknown",
            '.' => "empty",
            '#' => "bedrock",
            '%' => "wall",
            '$' => "goldwall",
            '@' => "gold",
            '<' or '>' or '^' or 'v' => "robot",
            _ => "unknown"
        };

        if (cell.TileClass != tile) {
            if (cell.TileClass != null) cell.Box.Classes.Remove(cell.TileClass);
            cell.Box.Classes.Add(tile);
            cell.TileClass = tile;
        }

        cell.Icon.IsVisible = symbol != '□' && symbol != '■';
        cell.Icon.RenderTransform = isRobot
            ? new RotateTransform(symbol switch { '>' => 90, 'v' => 180, '<' => 270, _ => 0 })
            : null;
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

    private void Drill_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        Global.compilerInstance?.ManualDrill();
    }

    private void Place_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        Global.compilerInstance?.ManualPlaceSupport();
    }

    private void Recharge_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        Global.compilerInstance?.ManualRecharge();
    }

    private void Drill_Type_Changed(object? sender, SelectionChangedEventArgs e) {
        if (_syncingDrill || Global.compilerInstance == null) return;
        if (sender is not ComboBox combo || combo.SelectedIndex < 0) return;

        // The XAML sets the initial index while the page is still being built: nothing to change then.
        if (combo.SelectedIndex == Global.compilerInstance.GetRobot()?.GetCurrentDrillIndex()) return;

        Global.compilerInstance.ManualChangeDrill(combo.SelectedIndex);
    }

    private void Run_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
    }

    private void Num_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e) {
        if (sender is NumericUpDown n && n.Value is null)
            n.Value = n.Minimum;
    }

    // Opens the log file (the second command-line argument) with the system's default program.
    private async void Show_Output_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        var vm = DataContext as EditorPageViewModel;

        try {
            string sourcePath = Path.GetFullPath(Global.globalOutputPath);

            if (!File.Exists(sourcePath)) {
                vm?.PushLogMessage("Output file not found: " + sourcePath);
                return;
            }

            var folders = await Global.Window!.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions {
                Title = "Choose where to export the output file",
                AllowMultiple = false
            });

            if (folders.Count == 0) return;

            string? exportDir = folders[0].TryGetLocalPath();
            if (exportDir is null) {
                vm?.PushLogMessage("The selected folder is not a local path.");
                return;
            }

            string destPath = Path.Combine(exportDir, Path.GetFileName(sourcePath));
            File.Copy(sourcePath, destPath, overwrite: true);
            vm?.PushLogMessage("Output exported to: " + destPath);

            OpenFolder(exportDir);
        } catch (Exception ex) {
            vm?.PushLogMessage("Could not export the output file: " + ex.Message);
        }
    }

    private static void OpenFolder(string folderPath) {
        if (OperatingSystem.IsWindows())
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folderPath}\"") { UseShellExecute = true });
        else if (OperatingSystem.IsMacOS())
            Process.Start("open", $"\"{folderPath}\"");
        else
            Process.Start("xdg-open", $"\"{folderPath}\"");
    }
}