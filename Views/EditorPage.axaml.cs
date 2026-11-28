using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using DuszaTake3.Blocks;
using DuszaTake3.ViewModels;
using Minescript;

namespace DuszaTake3.Views;

public partial class EditorPage : UserControl
{
    private const int MapMax = 15;
    private const int GridSize = MapMax + 2;
    private const double CellSize = 21;
    private const double ToolbarLabelsMinWidth = 1900;

    // Placeholder icon for every map tile; it is what a tile type without an icon of its own uses.
    private static readonly Bitmap FallbackIcon =
        new(AssetLoader.Open(new Uri("avares://DuszaTake3/Assets/Images/EmptyTile.png")));

    // Tile icons per tile type. A type listed here draws its own icon, every other type uses the fallback.
    public static readonly Dictionary<char, Bitmap> TileIcons = new();

    static EditorPage() {
        SetTileIcon('#', "avares://DuszaTake3/Assets/Images/HardRock.png");
        SetTileIcon('%', "avares://DuszaTake3/Assets/Images/SoftRock.png");
        SetTileIcon('$', "avares://DuszaTake3/Assets/Images/GoldRock.png");
        SetTileIcon('@', "avares://DuszaTake3/Assets/Images/Gold.png");
    }

    // Gives one tile type its own icon; a null or empty path puts the tile back on the fallback icon.
    public static void SetTileIcon(char tile, string? assetPath) {
        if (string.IsNullOrWhiteSpace(assetPath)) {
            TileIcons.Remove(tile);
            return;
        }

        TileIcons[tile] = new Bitmap(AssetLoader.Open(new Uri(assetPath)));
    }

    public static Bitmap GetTileIcon(char tile) =>
        TileIcons.TryGetValue(tile, out Bitmap? icon) ? icon : FallbackIcon;

    // The robot and the supports are separate layers, so they are drawn with their own pictures.
    public static readonly Bitmap RobotIcon = 
        new(AssetLoader.Open(new Uri("avares://DuszaTake3/Assets/Images/Jaqueen.png")));
    private static readonly Bitmap SupportIcon =
        new(AssetLoader.Open(new Uri("avares://DuszaTake3/Assets/Images/Support.png")));


    private bool isInitMapLoaded = false;

    public static List<List<char>> currentMap = [];
    public static int goldAmount = 0;
    private readonly HashSet<(int, int)> _visited = new();

    private readonly Dictionary<(int, int), MapCell> _cells = new();
    private readonly EditorPageViewModel _viewModel;

    // One map cell as a stack of layers: tile at the bottom, robot above it, support on top.
    private sealed class MapCell(Border box, Image tileIcon, Image robotIcon, Image supportIcon)
    {
        public Border Box { get; } = box;
        public Image TileIcon { get; } = tileIcon;
        public Image RobotIcon { get; } = robotIcon;
        public Image SupportIcon { get; } = supportIcon;
        public string? TileClass { get; set; }
        public bool Dimmed { get; set; }
    }

    public record VariableEntry(string Name, string Type, string Value);

    // What one cell shows: the tile under the robot, whether that tile is dimmed, and the two upper layers.
    private readonly record struct CellState(char Tile, bool Dimmed, bool HasRobot, char RobotArrow, bool HasSupport);

    // What is currently drawn on the map (map coordinates, not display coordinates)
    private CellState[,] _shown = new CellState[0, 0];
    private BlockDragController? _dragController;
    private bool _resizingOutput;
    private double _resizeStartY;
    private int _resizeStartHeight;

    private int _mapRows, _mapCols, _rowOffset, _colOffset;

    public EditorPage() {
        InitializeComponent();

        // The page owns its view model; without it none of the bindings in the XAML work.
        _viewModel = new EditorPageViewModel();
        DataContext = _viewModel;

        _dragController = new BlockDragController(this, DragOverlay, TrashZone);
        _dragController.Dropped += () => {
            _viewModel.Editor.PruneSelection();
            _viewModel.Editor.CommitHistory();
        };
        BlockViewArea.AddHandler(InputElement.PointerPressedEvent, OnBlockAreaPressed, RoutingStrategies.Tunnel);
        BlockViewArea.AddHandler(TextBox.TextChangedEvent, OnBlockTextChanged, RoutingStrategies.Bubble);
        BlockViewArea.AddHandler(SelectingItemsControl.SelectionChangedEvent, OnBlockSelectionChanged, RoutingStrategies.Bubble);
        BlockViewArea.AddHandler(InputElement.LostFocusEvent, OnBlockEditingDone, RoutingStrategies.Bubble);
        AddHandler(InputElement.KeyDownEvent, OnBlockKeyDown, RoutingStrategies.Bubble);
        AddHandler(InputElement.LostFocusEvent, OnOperandLostFocus, RoutingStrategies.Bubble);

        Compiler? compiler = Global.compilerInstance;
        if (compiler != null) compiler.OnMapChange += OnMapChanged;
        if (compiler != null) compiler.OnManualError += ShowManualError;
        if (compiler != null) compiler.OnCaveIn += ShowCaveInError;

        PopulateGridMap(Global.MapData);
        ShowAlreadyExploredCells(compiler?.GetMap());
        RefreshRobotStats(Global.compilerInstance?.GetRobot());

        _viewModel.OutputLogs.CollectionChanged += OutputScrollDown;

        if (Global.Window != null) Global.Window.SizeChanged += OnWindowSizeChanged;
        UpdateToolbarLabels();
    }

    private void OutputResize_PointerPressed(object? sender, PointerPressedEventArgs e) {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        _resizingOutput = true;
        _resizeStartY = e.GetPosition(this).Y;
        _resizeStartHeight = _viewModel.OutputMenuHeight;
        e.Pointer.Capture(OutputResizeHandle);
        e.Handled = true;
    }

    private void OutputResize_PointerMoved(object? sender, PointerEventArgs e) {
        if (!_resizingOutput) return;

        int height = (int)Math.Round(_resizeStartHeight + (_resizeStartY - e.GetPosition(this).Y));
        _viewModel.OutputMenuHeight = Math.Clamp(height,
            EditorPageViewModel.OutputMenuMinimum, EditorPageViewModel.OutputMenuMaximum);
        e.Handled = true;
    }

    private void OutputResize_PointerReleased(object? sender, PointerReleasedEventArgs e) {
        _resizingOutput = false;
        e.Pointer.Capture(null);
    }

    private void OutputResize_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) {
        _resizingOutput = false;
    }

    private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e) {
        UpdateToolbarLabels();
    }

    private void UpdateToolbarLabels() {
        double width = Global.Window?.ClientSize.Width ?? 0;
        _viewModel.ToolbarLabelsVisible = width <= 0 || width >= ToolbarLabelsMinWidth;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) {
        base.OnDetachedFromVisualTree(e);
        if (Global.Window != null) Global.Window.SizeChanged -= OnWindowSizeChanged;
    }

    private void OnBlockAreaPressed(object? sender, PointerPressedEventArgs e) {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (e.Source is not Visual source) return;

        foreach (Visual visual in source.GetSelfAndVisualAncestors()) {
            if (visual is Border { DataContext: BlockNode node } && visual.Classes.Contains("block")) {
                if (!IsSelectable(node)) continue;

                _viewModel.Editor.Select(node);
                return;
            }

            if (visual is FoldPanel { DataContext: BlockNode folded }) {
                if (!IsSelectable(folded)) continue;

                _viewModel.Editor.Select(folded);
                return;
            }
        }

        _viewModel.Editor.Select(null);
    }

    private static bool IsSelectable(BlockNode node) =>
        node.Kind != BlockKind.Expression && node.Kind != BlockKind.Argument &&
        !(node is CallBlock { Expression: not null });

    private void OnBlockKeyDown(object? sender, KeyEventArgs e) {
        if (e.Handled) return;
        if (e.Source is Visual source && IsTextInput(source)) return;

        bool control = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta);
        bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        bool blockView = _viewModel.BlockViewVisibility;

        IRelayCommand? command = e.Key switch {
            Key.Delete => _viewModel.Editor.DeleteBlockCommand,
            Key.Z when control && shift && blockView => _viewModel.Editor.RedoCommand,
            Key.Z when control && blockView => _viewModel.Editor.UndoCommand,
            Key.Y when control && blockView => _viewModel.Editor.RedoCommand,
            Key.C when control => _viewModel.Editor.CopyBlockCommand,
            Key.V when control => _viewModel.Editor.PasteBlockCommand,
            Key.D when control => _viewModel.Editor.DuplicateBlockCommand,
            _ => null
        };

        if (command == null || !command.CanExecute(null)) return;

        command.Execute(null);
        e.Handled = true;
    }

    private void OnBlockTextChanged(object? sender, TextChangedEventArgs e) {
        _viewModel.Editor.NoteEdit();
    }

    private void OnBlockSelectionChanged(object? sender, SelectionChangedEventArgs e) {
        _viewModel.Editor.CommitHistory();
    }

    private void OnBlockEditingDone(object? sender, RoutedEventArgs e) {
        if (e.Source is TextBox) _viewModel.Editor.CommitHistory();
    }

    private static bool IsTextInput(Visual source) {
        foreach (Visual visual in source.GetSelfAndVisualAncestors()) {
            if (visual is TextBox || visual is NumericUpDown) return true;
        }

        return false;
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
        _viewModel.Statistics.Refresh();

        RenderMap(newMap);

        LoadVariables(variables);
    }

    // Battery charge, the drill in use with what is left of it, and the gold collected.
    private void RefreshRobotStats(Minescript.Robot? robot) {
        goldDisplay.Text = goldAmount.ToString() + "@";

        if (robot == null) {
            batteryDisplay.Text = Global.BatteryDefined ? "-" : "Not defined";
            drillDisplay.Text = "-";
            return;
        }

        batteryDisplay.Text = Global.BatteryDefined ? robot.GetBattery().ToString() : "Not defined";

        int drillIndex = drillType.SelectedIndex == 1 ? 1 : 0;
        var drill = drillIndex == 1 ? robot.GetGoldDrill() : robot.GetWallDrill();
        string drillName = drillIndex == 1 ? "Gold" : "Wall";

        drillDisplay.Text = drill == null
            ? "-"
            : drillName + " " + (int)Math.Round(drill.RemainingPercent) + "%";
    }

    private void LoadVariables(Dictionary<string, M_Object> variables) {
        variablesTable.ItemsSource = variables
            .Select(p => new VariableEntry(p.Key, TypeName(p.Value), FormatValue(p.Value)))
            .ToList();

        // The value panel only appears once a run has produced values; after that its eye button
        // controls it and the program does not hide it again.
        if (variables.Count > 0 && !_viewModel.ValueLogAvailable) {
            _viewModel.ValueLogAvailable = true;
            _viewModel.ValueLogVisibility = true;
        }
    }

    private static string TypeName(M_Object value) => value.GetObjectType() switch
    {
        M_TYPES.M_BOOLEAN_LIT => "boolean",
        M_TYPES.M_LIST => "list",
        _ => "integer"
    };

    private static string FormatValue(M_Object value) =>
        FormatValue(value, new HashSet<object>(ReferenceEqualityComparer.Instance));

    private static string FormatValue(M_Object value, HashSet<object> seen) {
        if (value.GetObjectType() != M_TYPES.M_LIST) return value.ToString();

        var list = (List<M_Object>)value.GetValue();
        if (!seen.Add(list)) return "[...]";

        string text = "[" + string.Join(", ", list.Select(item => FormatValue(item, seen))) + "]";
        seen.Remove(list);
        return text;
    }

    // The starting cell was revealed before this page existed (the run already began), so it is drawn
    // as discovered instead of unknown until the first map change arrives.
    private void ShowAlreadyExploredCells(Minescript.Map? map) {
        if (map == null) return;

        foreach ((int, int) cell in map.GetExplored()) {
            _visited.Add(cell);
        }

        // The loaded map still holds the robot character where it started; the map model already
        // turned that cell into floor, so the tile under the robot gets the floor colour.
        RenderMap(map.GetMap());
    }

    private void PopulateGridMap(List<List<char>> inputMap) {
        GameDisplayMap.Children.Clear();
        GameDisplayMap.RowDefinitions.Clear();
        GameDisplayMap.ColumnDefinitions.Clear();
        _cells.Clear();
        _visited.Clear();

        for (int i = 0; i < GridSize; i++) {
            GameDisplayMap.RowDefinitions.Add(new RowDefinition(CellSize, GridUnitType.Pixel));
            GameDisplayMap.ColumnDefinitions.Add(new ColumnDefinition(CellSize, GridUnitType.Pixel));
        }

        GameDisplayMap.Width = GridSize * CellSize;
        GameDisplayMap.Height = GridSize * CellSize;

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

                var tileIcon = new Image {
                    Source = FallbackIcon,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(1),
                    IsVisible = false
                };

                var robotIcon = new Image {
                    Source = RobotIcon,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(1),
                    IsVisible = false
                };

                var supportIcon = new Image {
                    Source = SupportIcon,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(1),
                    IsVisible = false
                };

                // The order of these children is the layer order: tile, robot, support.
                var layers = new Grid();
                layers.Children.Add(tileIcon);
                layers.Children.Add(robotIcon);
                layers.Children.Add(supportIcon);

                var box = new Border { Child = layers };
                box.Classes.Add("mapCell");

                var cell = new MapCell(box, tileIcon, robotIcon, supportIcon);
                RenderCell(cell, new CellState(isBorder ? '□' : '■', false, false, '\0', false));

                Grid.SetRow(box, r + _rowOffset);
                Grid.SetColumn(box, c + _colOffset);
                GameDisplayMap.Children.Add(box);
                _cells[(r + _rowOffset, c + _colOffset)] = cell;
            }
        }

        _shown = new CellState[_mapRows, _mapCols];
        for (int r = 0; r < _mapRows; r++)
            for (int c = 0; c < _mapCols; c++) {
                _shown[r, c] = new CellState('■', false, false, '\0', false);
                RenderCell(_cells[(r + 1 + _rowOffset, c + 1 + _colOffset)], _shown[r, c]);
            }

        isInitMapLoaded = true;
        RenderMap(inputMap);
    }

    private void RenderMap(List<List<char>> map) {
        var compiler = Global.compilerInstance;
        var robot = compiler?.GetRobot();
        if (robot == null) return;

        var mapModel = compiler?.GetMap();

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
                bool isVisited = _visited.Contains((r, c));
                bool isSensor = facing == (r, c);
                bool isRobot = r == robotRow && c == robotCol;

                // The tile is what the map holds; the robot no longer replaces it, it sits on top of it.
                char tile = isVisited || isSensor ? map[r][c] : '■';

                var state = new CellState(
                    tile,
                    // a cell the sensor only glimpsed is drawn dimmer than a visited one
                    isSensor && !isVisited,
                    isRobot,
                    isRobot ? arrow : '\0',
                    mapModel?.IsSupport(c, r) ?? false);

                if (_shown[r, c] == state) continue;
                _shown[r, c] = state;

                RenderCell(_cells[(r + 1 + _rowOffset, c + 1 + _colOffset)], state);
            }
        }
    }

    // Every tile is a glass plaque with an icon on it; the tile class picks the colours.
    // The robot and the supports are extra layers above the plaque, so the tile stays visible under them.
    private static void RenderCell(MapCell cell, CellState state) {
        string tile = TileClassFor(state.Tile, state.HasSupport);

        if (cell.TileClass != tile) {
            if (cell.TileClass != null) cell.Box.Classes.Remove(cell.TileClass);
            cell.Box.Classes.Add(tile);
            cell.TileClass = tile;
        }

        if (cell.Dimmed != state.Dimmed) {
            if (state.Dimmed) cell.Box.Classes.Add("dim");
            else cell.Box.Classes.Remove("dim");
            cell.Dimmed = state.Dimmed;
        }

        // Tile layer: its own icon, and it stays visible while the robot stands on the cell.
        cell.TileIcon.Source = GetTileIcon(state.Tile);
        cell.TileIcon.IsVisible = state.Tile != '□' && state.Tile != '■';

        // Robot layer: the arrow shows which way it faces.
        cell.RobotIcon.IsVisible = state.HasRobot;
        cell.RobotIcon.RenderTransform = state.HasRobot
            ? new RotateTransform(state.RobotArrow switch { '>' => 90, 'v' => 180, '<' => 270, _ => 0 })
            : null;

        // Support layer: above the robot, so the robot passes underneath it.
        cell.SupportIcon.IsVisible = state.HasSupport;
    }

    // A supported empty cell is drawn greener than a plain empty one; every other type keeps its colour.
    public static string TileClassFor(char symbol, bool hasSupport) => symbol switch {
        '□' => "frame",
        '■' => "unknown",
        '.' => hasSupport ? "emptysupport" : "empty",
        '#' => "bedrock",
        '%' => "wall",
        '$' => "goldwall",
        '@' => "gold",
        _ => "unknown"
    };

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
        DRILL_TYPES drill = drillType.SelectedIndex == 1 ? DRILL_TYPES.GOLD_DRILL : DRILL_TYPES.WALL_DRILL;
        Global.compilerInstance?.ManualDrill(drill);
    }

    private void Place_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        Global.compilerInstance?.ManualPlaceSupport();
    }

    private void ChangeBattery_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        Global.compilerInstance?.ManualChangeBattery();
    }

    // A manual control was rejected: warn about it in a modal window, so the main window cannot be
    // focused again until the popup is closed with OK or its close button.
    private void ShowManualError(string message) {
        var popup = new ErrorPopup(message, true, true);

        if (message == M_ERROR.E_CAVE_IN.ToString()) {
            popup.Closed += (_, _) => Global.compilerInstance?.ResetRun();
        } else {
            popup.Closed += (_, _) => {
                if (popup.ResetRequested) Global.compilerInstance?.ResetRun();
            };
        }

        PopupHost.ShowModal(popup, Global.Window);
    }

    private void ShowCaveInError() {
        var popup = new ErrorPopup(M_ERROR.E_CAVE_IN.ToString(), false);
        popup.Closed += (_, _) => Global.compilerInstance?.ResetRun();
        PopupHost.ShowModal(popup, Global.Window);
    }

    // The power configuration lives in its own window, so it can stay open over the map.
    private void Config_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        PopupHost.ShowModal(new ConfigPopup(_viewModel), Global.Window);
    }

    private void Drill_Type_Changed(object? sender, SelectionChangedEventArgs e) {
        if (drillDisplay is null || Global.compilerInstance == null) return;
        if (sender is not ComboBox combo || combo.SelectedIndex < 0) return;

        // The XAML sets the initial index while the page is still being built: nothing to change then.
        RefreshRobotStats(Global.compilerInstance.GetRobot());
    }

    private void Run_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
    }

    // Drops the loaded file and goes back to the file select page.
    private async void LoadNewInput_Button_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        if (!await ConfirmPopup.Confirm(Global.Window, "Do you really want to go back and open a new file? The current file will be unloaded.")) return;

        Global.ResetLoad();
        MainViewModel.ChangeToHome();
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
                vm?.PushLogMessage("Output file not found: " + sourcePath, ConsoleLogType.Error);
                return;
            }

            var folders = await Global.Window!.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions {
                Title = "Choose where to export the output file",
                AllowMultiple = false
            });

            if (folders.Count == 0) return;

            string? exportDir = folders[0].TryGetLocalPath();
            if (exportDir is null) {
                vm?.PushLogMessage("The selected folder is not a local path.", ConsoleLogType.Error);
                return;
            }

            string destPath = Path.Combine(exportDir, Path.GetFileName(sourcePath));
            File.Copy(sourcePath, destPath, overwrite: true);
            vm?.PushLogMessage("Output exported to: " + destPath);

            OpenFolder(exportDir);
        } catch (Exception ex) {
            vm?.PushLogMessage("Could not export the output file: " + ex.Message, ConsoleLogType.Error);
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