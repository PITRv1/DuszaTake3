using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using DuszaTake3.ViewModels;
using MineScript;

namespace DuszaTake3.Views;

public partial class InputCreatorPage : UserControl
{
    private const double CellSize = 21;

    private readonly InputCreatorViewModel _viewModel;
    private CreatorCell?[,]? _mapCells;
    private ScrollViewer? _codeScroll;
    private bool _painting;
    private bool _syncingVersion;

    private sealed class CreatorCell(Border box, Image tile, Image robot)
    {
        public Border Box { get; } = box;
        public Image Tile { get; } = tile;
        public Image Robot { get; } = robot;
        public string? TileClass { get; set; }
    }

    public InputCreatorPage() {
        InitializeComponent();

        _viewModel = (InputCreatorViewModel)DataContext!;
        _viewModel.MapChanged += RenderMap;
        _viewModel.PropertyChanged += (_, args) => {
            switch (args.PropertyName) {
                case nameof(InputCreatorViewModel.Version):
                    SyncVersionBox();
                    break;
                case nameof(InputCreatorViewModel.PreviewText):
                    UpdatePreviewLineNumbers();
                    break;
            }
        };

        CodeBox.TextChanged += (_, _) => UpdateLineNumbers();
        CodeBox.TemplateApplied += (_, _) => HookCodeScroll();
        CodeBox.LayoutUpdated += (_, _) => HookCodeScroll();

        PreviewScroll.PropertyChanged += (_, args) => {
            if (args.Property == ScrollViewer.OffsetProperty)
                PreviewLineScroll.Offset = new Vector(0, PreviewScroll.Offset.Y);
        };

        UpdateLineNumbers();
        UpdatePreviewLineNumbers();
        RenderMap();
        SyncVersionBox();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) {
        base.OnAttachedToVisualTree(e);
        HookCodeScroll();
        RenderMap();
    }

    private void HookCodeScroll() {
        ScrollViewer? scroll = CodeBox.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        if (scroll == null || ReferenceEquals(scroll, _codeScroll)) return;

        _codeScroll = scroll;
        scroll.PropertyChanged += (_, args) => {
            if (args.Property == ScrollViewer.OffsetProperty)
                LineNumberScroll.Offset = new Vector(0, scroll.Offset.Y);
        };
    }

    private void UpdateLineNumbers() {
        string text = CodeBox.Text ?? "";

        LineNumbers.Text = string.Join("\n", Enumerable.Range(1, CountLines(text)));
    }

    private void UpdatePreviewLineNumbers() {
        PreviewLineNumbers.Text = string.Join("\n", Enumerable.Range(1, CountLines(_viewModel.PreviewText)));
    }

    private static int CountLines(string? text) {
        int count = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').Length;

        return Math.Max(count, 1);
    }

    private void RenderMap() {
        int rows = _viewModel.MapHeight;
        int cols = _viewModel.MapWidth;

        if (_mapCells == null || _mapCells.GetLength(0) != rows || _mapCells.GetLength(1) != cols)
            BuildMap(rows, cols);

        for (int row = 0; row < rows; row++)
            for (int col = 0; col < cols; col++)
                RenderCell(_mapCells![row, col]!, _viewModel.GetCell(row, col));
    }

    private void BuildMap(int rows, int cols) {
        MapGrid.Children.Clear();
        MapGrid.RowDefinitions.Clear();
        MapGrid.ColumnDefinitions.Clear();

        MapGrid.Width = cols * CellSize;
        MapGrid.Height = rows * CellSize;

        for (int i = 0; i < rows; i++)
            MapGrid.RowDefinitions.Add(new RowDefinition(CellSize, GridUnitType.Pixel));
        for (int i = 0; i < cols; i++)
            MapGrid.ColumnDefinitions.Add(new ColumnDefinition(CellSize, GridUnitType.Pixel));

        _mapCells = new CreatorCell[rows, cols];

        for (int row = 0; row < rows; row++)
            for (int col = 0; col < cols; col++) {
                var tile = new Image { Stretch = Stretch.Uniform, Margin = new Thickness(1), IsVisible = false };
                var robot = new Image {
                    Source = EditorPage.RobotIcon,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(1),
                    IsVisible = false
                };

                var layers = new Grid();
                layers.Children.Add(tile);
                layers.Children.Add(robot);

                var box = new Border { Child = layers };
                box.Classes.Add("mapCell");

                Grid.SetRow(box, row);
                Grid.SetColumn(box, col);
                MapGrid.Children.Add(box);

                _mapCells[row, col] = new CreatorCell(box, tile, robot);
            }
    }

    private static void RenderCell(CreatorCell cell, char symbol) {
        bool isRobot = symbol is '>' or 'v' or '<' or '^';
        string tileClass = isRobot ? "empty" : EditorPage.TileClassFor(symbol, false);

        if (cell.TileClass != tileClass) {
            if (cell.TileClass != null) cell.Box.Classes.Remove(cell.TileClass);
            cell.Box.Classes.Add(tileClass);
            cell.TileClass = tileClass;
        }

        cell.Tile.Source = EditorPage.GetTileIcon(isRobot ? '.' : symbol);
        cell.Tile.IsVisible = true;

        cell.Robot.IsVisible = isRobot;
        cell.Robot.RenderTransform = isRobot
            ? new RotateTransform(symbol switch { '>' => 90, 'v' => 180, '<' => 270, _ => 0 })
            : null;
    }

    private void Map_PointerPressed(object? sender, PointerPressedEventArgs e) {
        if (!e.GetCurrentPoint(MapGrid).Properties.IsLeftButtonPressed) return;

        _painting = true;
        e.Pointer.Capture(MapGrid);
        PaintAt(e.GetPosition(MapGrid));
    }

    private void Map_PointerMoved(object? sender, PointerEventArgs e) {
        if (!_painting) return;
        PaintAt(e.GetPosition(MapGrid));
    }

    private void Map_PointerReleased(object? sender, PointerReleasedEventArgs e) {
        _painting = false;
        e.Pointer.Capture(null);
    }

    private void PaintAt(Point point) {
        int col = (int)(point.X / CellSize);
        int row = (int)(point.Y / CellSize);

        _viewModel.PaintCell(row, col);
    }

    private void SyncVersionBox() {
        _syncingVersion = true;
        VersionBox.SelectedIndex = _viewModel.IsVersion2 ? 1 : 0;
        _syncingVersion = false;
    }

    private async void Version_SelectionChanged(object? sender, SelectionChangedEventArgs e) {
        if (_syncingVersion) return;

        InputFileVersion target = VersionBox.SelectedIndex == 1 ? InputFileVersion.V2 : InputFileVersion.V1;
        SyncVersionBox();

        if (target == _viewModel.Version) return;

        if (await _viewModel.ConfirmVersionChangeAsync(target)) SyncVersionBox();
    }

    private async void EnergyTab_Click(object? sender, RoutedEventArgs e) {
        if (_viewModel.IsVersion2) return;

        if (await _viewModel.ConfirmVersionChangeAsync(InputFileVersion.V2)) SyncVersionBox();
    }

    private void Num_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e) {
        if (sender is NumericUpDown n && n.Value is null)
            n.Value = n.Minimum;
    }
}
