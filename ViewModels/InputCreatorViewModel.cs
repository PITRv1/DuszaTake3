using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DuszaTake3.Views;
using MineScript;

namespace DuszaTake3.ViewModels;

public partial class BatteryEntry : ObservableObject
{
    [ObservableProperty]
    public partial int Size { get; set; } = InputFile.DefaultBatterySize;
}

public partial class MapBrush : ObservableObject
{
    public char Symbol { get; }
    public string Label { get; }
    public Bitmap Icon { get; }
    public bool IsRobot { get; }
    public bool IsEmpty => Symbol == '.';
    public bool IsWall => Symbol == '%';
    public bool IsBedrock => Symbol == '#';
    public bool IsGoldWall => Symbol == '$';
    public bool IsGold => Symbol == '@';

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public MapBrush(char symbol, string label, Bitmap icon) {
        Symbol = symbol;
        Label = label;
        Icon = icon;
        IsRobot = symbol is '>' or 'v' or '<' or '^';
    }
}

public partial class InputCreatorViewModel : ViewModelBase
{
    private const string LoadErrorText =
        "Incorrect or corrupted file contents detected. The current content was kept.";

    private readonly DispatcherTimer _codeTimer;
    private char[,] _cells = new char[InputFile.MapMaximum, InputFile.MapMaximum];
    private bool _suppressContent;
    private bool _suppressMapResize;
    private bool _syncingEnergy;

    public ObservableCollection<BatteryEntry> Batteries { get; } = new();
    public ObservableCollection<MapBrush> Brushes { get; } = new();
    public MapBrush? SelectedBrush { get; private set; }

    public event Action? MapChanged;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVersion2))]
    public partial InputFileVersion Version { get; set; } = InputFileVersion.V2;

    public bool IsVersion2 => Version == InputFileVersion.V2;

    [ObservableProperty]
    public partial int EnergyIdle { get; set; } = 1;

    [ObservableProperty]
    public partial int EnergyMove { get; set; } = 3;

    [ObservableProperty]
    public partial int EnergyRotate { get; set; } = 3;

    [ObservableProperty]
    public partial int EnergyMineHere { get; set; } = 2;

    [ObservableProperty]
    public partial int EnergyDrillGold { get; set; } = 4;

    [ObservableProperty]
    public partial int EnergyDrillRock { get; set; } = 1;

    [ObservableProperty]
    public partial int EnergyPlaceSupport { get; set; } = 2;

    [ObservableProperty]
    public partial int EnergyIdleSlider { get; set; } = 1;

    [ObservableProperty]
    public partial int EnergyMoveSlider { get; set; } = 3;

    [ObservableProperty]
    public partial int EnergyRotateSlider { get; set; } = 3;

    [ObservableProperty]
    public partial int EnergyMineHereSlider { get; set; } = 2;

    [ObservableProperty]
    public partial int EnergyDrillGoldSlider { get; set; } = 4;

    [ObservableProperty]
    public partial int EnergyDrillRockSlider { get; set; } = 1;

    [ObservableProperty]
    public partial int EnergyPlaceSupportSlider { get; set; } = 2;

    [ObservableProperty]
    public partial int RockDrill { get; set; } = InputFile.DefaultRockDrillDurability;

    [ObservableProperty]
    public partial int GoldDrill { get; set; } = InputFile.DefaultGoldDrillDurability;

    [ObservableProperty]
    public partial int MapWidth { get; set; } = 15;

    [ObservableProperty]
    public partial int MapHeight { get; set; } = 15;

    [ObservableProperty]
    public partial string MapMessage { get; set; } = "";

    [ObservableProperty]
    public partial bool MapValid { get; set; } = true;

    [ObservableProperty]
    public partial string CodeText { get; set; } = "";

    [ObservableProperty]
    public partial string CodeStatus { get; set; } = "";

    [ObservableProperty]
    public partial bool CodeValid { get; set; } = true;

    [ObservableProperty]
    public partial string PreviewText { get; set; } = "";

    [ObservableProperty]
    public partial string ExportMessage { get; set; } = "";

    [ObservableProperty]
    public partial bool CanExport { get; set; }

    [ObservableProperty]
    public partial bool IsDirty { get; set; }

    public InputCreatorViewModel() {
        _suppressContent = true;

        AddBatteryEntry(InputFile.DefaultBatterySize);
        CreateDefaultMap();
        CreateBrushes();

        _codeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _codeTimer.Tick += (_, _) => {
            _codeTimer.Stop();
            ValidateCodeNow();
        };

        ValidateCodeNow();
        _suppressContent = false;
        IsDirty = false;
    }

    private void CreateDefaultMap() {
        List<string> rows = InputFile.CreateEmpty(MapWidth, MapHeight).MapRows;

        _cells = new char[MapHeight, MapWidth];

        for (int row = 0; row < MapHeight; row++)
            for (int col = 0; col < MapWidth; col++)
                _cells[row, col] = rows[row][col];

        UpdateMapState();
    }

    private void CreateBrushes() {
        Brushes.Add(new MapBrush('.', "Empty", EditorPage.GetTileIcon('.')));
        Brushes.Add(new MapBrush('%', "Soft rock", EditorPage.GetTileIcon('%')));
        Brushes.Add(new MapBrush('#', "Hard rock", EditorPage.GetTileIcon('#')));
        Brushes.Add(new MapBrush('$', "Gold rock", EditorPage.GetTileIcon('$')));
        Brushes.Add(new MapBrush('@', "Gold", EditorPage.GetTileIcon('@')));
        Brushes.Add(new MapBrush('>', "Robot", EditorPage.RobotIcon));

        SelectedBrush = Brushes[0];
        SelectedBrush.IsSelected = true;
    }

    public char GetCell(int row, int col) => _cells[row, col];

    public void PaintCell(int row, int col) {
        if (SelectedBrush == null) return;
        if (row < 0 || col < 0 || row >= MapHeight || col >= MapWidth) return;

        if (SelectedBrush.IsRobot) {
            char facing = FindRobot();
            if (facing == '\0') facing = '>';
            ClearRobots();
            _cells[row, col] = facing;
        } else {
            _cells[row, col] = SelectedBrush.Symbol;
        }

        UpdateMapState();
        MapChanged?.Invoke();
        OnContentChanged();
    }

    private char FindRobot() {
        for (int row = 0; row < MapHeight; row++)
            for (int col = 0; col < MapWidth; col++)
                if (IsRobotCell(_cells[row, col])) return _cells[row, col];

        return '\0';
    }

    private static bool IsRobotCell(char symbol) => symbol is '>' or 'v' or '<' or '^';

    private void ClearRobots() {
        for (int row = 0; row < MapHeight; row++)
            for (int col = 0; col < MapWidth; col++)
                if (IsRobotCell(_cells[row, col])) _cells[row, col] = '.';
    }

    private void UpdateMapState() {
        int robots = 0;

        for (int row = 0; row < MapHeight; row++)
            for (int col = 0; col < MapWidth; col++)
                if (IsRobotCell(_cells[row, col])) robots++;

        MapValid = robots == 1;
        MapMessage = robots switch {
            0 => "The map has no robot cell. Paint exactly one robot.",
            1 => "",
            _ => "The map is syntactically incorrect: it has " + robots + " robot cells. Keep exactly one."
        };
    }

    partial void OnMapWidthChanged(int value) {
        if (_suppressMapResize) return;

        int clamped = Math.Clamp(value, InputFile.MapMinimum, InputFile.MapMaximum);
        if (clamped != value) {
            MapWidth = clamped;
            return;
        }

        ResizeMap();
    }

    partial void OnMapHeightChanged(int value) {
        if (_suppressMapResize) return;

        int clamped = Math.Clamp(value, InputFile.MapMinimum, InputFile.MapMaximum);
        if (clamped != value) {
            MapHeight = clamped;
            return;
        }

        ResizeMap();
    }

    private void ResizeMap() {
        int oldHeight = _cells.GetLength(0);
        int oldWidth = _cells.GetLength(1);
        var cells = new char[MapHeight, MapWidth];

        for (int row = 0; row < MapHeight; row++)
            for (int col = 0; col < MapWidth; col++)
                cells[row, col] = row < oldHeight && col < oldWidth ? _cells[row, col] : '.';

        _cells = cells;

        UpdateMapState();
        MapChanged?.Invoke();
        OnContentChanged();
    }

    private void ApplyMap(InputFile file) {
        _suppressMapResize = true;
        MapWidth = file.Width;
        MapHeight = file.Height;
        _suppressMapResize = false;

        var cells = new char[file.Height, file.Width];

        for (int row = 0; row < file.Height; row++)
            for (int col = 0; col < file.Width; col++)
                cells[row, col] = file.MapRows[row][col];

        _cells = cells;

        UpdateMapState();
        MapChanged?.Invoke();
    }

    private void ApplyCode(InputFile file) {
        CodeText = string.Join("\n", file.CodeLines);
    }

    private void ApplyEnergy(InputFile file) {
        PowerConfig config = PowerConfig.FromValues(file.EnergyCosts);

        EnergyIdle = ClampEnergy(config.Idle);
        EnergyMove = ClampEnergy(config.Move);
        EnergyRotate = ClampEnergy(config.Rotate);
        EnergyMineHere = ClampEnergy(config.MineHere);
        EnergyDrillGold = ClampEnergy(config.DrillGold);
        EnergyDrillRock = ClampEnergy(config.DrillRock);
        EnergyPlaceSupport = ClampEnergy(config.PlaceSupport);

        EnergyIdleSlider = ClampSlider(config.Idle);
        EnergyMoveSlider = ClampSlider(config.Move);
        EnergyRotateSlider = ClampSlider(config.Rotate);
        EnergyMineHereSlider = ClampSlider(config.MineHere);
        EnergyDrillGoldSlider = ClampSlider(config.DrillGold);
        EnergyDrillRockSlider = ClampSlider(config.DrillRock);
        EnergyPlaceSupportSlider = ClampSlider(config.PlaceSupport);

        Batteries.Clear();

        foreach (int size in file.Batteries.Take(InputFile.MaximumBatteries))
            AddBatteryEntry(Math.Clamp(size, InputFile.BatterySizeMinimum, InputFile.BatterySizeMaximum));

        if (Batteries.Count == 0) AddBatteryEntry(InputFile.DefaultBatterySize);

        RockDrill = Math.Clamp(file.RockDrillDurability.FirstOrDefault(InputFile.DefaultRockDrillDurability),
            InputFile.DrillDurabilityMinimum, InputFile.DrillDurabilityMaximum);
        GoldDrill = Math.Clamp(file.GoldDrillDurability.FirstOrDefault(InputFile.DefaultGoldDrillDurability),
            InputFile.DrillDurabilityMinimum, InputFile.DrillDurabilityMaximum);
    }

    private static int ClampEnergy(int value) => Math.Clamp(value, 0, EditorPageViewModel.PowerValueMaximum);

    private static int ClampSlider(int value) =>
        Math.Clamp(value, 0, EditorPageViewModel.PowerSliderMaximum);

    private void ResetEnergy() {
        PowerConfig defaults = PowerConfig.CreateDefault();

        EnergyIdle = defaults.Idle;
        EnergyMove = defaults.Move;
        EnergyRotate = defaults.Rotate;
        EnergyMineHere = defaults.MineHere;
        EnergyDrillGold = defaults.DrillGold;
        EnergyDrillRock = defaults.DrillRock;
        EnergyPlaceSupport = defaults.PlaceSupport;

        EnergyIdleSlider = ClampSlider(defaults.Idle);
        EnergyMoveSlider = ClampSlider(defaults.Move);
        EnergyRotateSlider = ClampSlider(defaults.Rotate);
        EnergyMineHereSlider = ClampSlider(defaults.MineHere);
        EnergyDrillGoldSlider = ClampSlider(defaults.DrillGold);
        EnergyDrillRockSlider = ClampSlider(defaults.DrillRock);
        EnergyPlaceSupportSlider = ClampSlider(defaults.PlaceSupport);

        Batteries.Clear();
        AddBatteryEntry(InputFile.DefaultBatterySize);

        RockDrill = InputFile.DefaultRockDrillDurability;
        GoldDrill = InputFile.DefaultGoldDrillDurability;
    }

    private void AddBatteryEntry(int size) {
        var entry = new BatteryEntry { Size = size };
        entry.PropertyChanged += Battery_PropertyChanged;
        Batteries.Add(entry);
        NotifyBatteryCommands();
    }

    private void Battery_PropertyChanged(object? sender, PropertyChangedEventArgs e) {
        if (e.PropertyName == nameof(BatteryEntry.Size)) OnContentChanged();
    }

    [RelayCommand(CanExecute = nameof(CanAddBattery))]
    private void AddBattery() {
        AddBatteryEntry(InputFile.DefaultBatterySize);
        OnContentChanged();
    }

    private bool CanAddBattery() => Batteries.Count < InputFile.MaximumBatteries;

    [RelayCommand(CanExecute = nameof(CanRemoveBattery))]
    private void RemoveBattery(BatteryEntry entry) {
        if (Batteries.Count <= 1) return;

        entry.PropertyChanged -= Battery_PropertyChanged;
        Batteries.Remove(entry);
        NotifyBatteryCommands();
        OnContentChanged();
    }

    private bool CanRemoveBattery(BatteryEntry entry) => Batteries.Count > 1;

    private void NotifyBatteryCommands() {
        AddBatteryCommand.NotifyCanExecuteChanged();
        RemoveBatteryCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void SelectBrush(MapBrush brush) {
        foreach (MapBrush item in Brushes) item.IsSelected = ReferenceEquals(item, brush);
        SelectedBrush = brush;
    }

    public void ApplyVersion(InputFileVersion version) {
        if (version == Version) return;

        _suppressContent = true;
        ResetEnergy();
        Version = version;
        _suppressContent = false;

        OnContentChanged();
    }

    public async Task<bool> ConfirmVersionChangeAsync(InputFileVersion version) {
        if (version == Version) return false;

        string message = version == InputFileVersion.V2
            ? "Turning on the energy definitions converts the file in creation to version 2 (.upm2). Continue?"
            : "Switching to version 1 (.txt) permanently deletes the energy configuration from the file in creation. Continue?";

        bool confirmed = await ConfirmPopup.Confirm(Global.Window, message, "Continue", "Cancel");
        if (confirmed) ApplyVersion(version);

        return confirmed;
    }

    [RelayCommand]
    private async Task ImportAllFromFile() {
        string? path = await PickInputPathAsync("Choose input file");
        if (path == null) return;

        try {
            InputFile file = InputFile.Parse(path);
            ApplyDocument(file);
        } catch (Exception) {
            await ErrorPopup.Show(Global.Window, LoadErrorText);
        }
    }

    private void ApplyDocument(InputFile file) {
        _suppressContent = true;

        Version = file.Version;
        ApplyEnergy(file);
        ApplyMap(file);
        ApplyCode(file);

        _suppressContent = false;

        ValidateCodeNow();
        IsDirty = false;
    }

    [RelayCommand]
    private async Task LoadMapFromFile() {
        if (!await ConfirmPopup.Confirm(Global.Window,
                "Loading a map from a file deletes your current map changes. Continue?",
                "Load map", "Cancel")) return;

        string? path = await PickInputPathAsync("Choose a file to load the map from");
        if (path == null) return;

        try {
            InputFile file = InputFile.Parse(path);
            _suppressContent = true;
            ApplyMap(file);
            _suppressContent = false;
            OnContentChanged();
        } catch (Exception) {
            _suppressContent = false;
            await ErrorPopup.Show(Global.Window, LoadErrorText);
        }
    }

    [RelayCommand]
    private async Task LoadCodeFromFile() {
        if (!await ConfirmPopup.Confirm(Global.Window,
                "Loading code from a file deletes your current code changes. Continue?",
                "Load code", "Cancel")) return;

        string? path = await PickInputPathAsync("Choose a file to load the code from");
        if (path == null) return;

        try {
            InputFile file = InputFile.Parse(path);
            _suppressContent = true;
            ApplyCode(file);
            _suppressContent = false;
            ValidateCodeNow();
            OnContentChanged();
        } catch (Exception) {
            _suppressContent = false;
            await ErrorPopup.Show(Global.Window, LoadErrorText);
        }
    }

    private static async Task<string?> PickInputPathAsync(string title) {
        Window? window = Global.Window;
        if (window == null) return null;

        FilePickerOpenOptions options = new() {
            Title = title,
            FileTypeFilter = [
                new FilePickerFileType("MineScript files") {
                    Patterns = ["*.txt", "*.upm2"],
                    MimeTypes = ["text/plain"]
                }
            ]
        };

        var files = await window.StorageProvider.OpenFilePickerAsync(options);
        return files.Count == 0 ? null : files[0].Path.LocalPath;
    }

    [RelayCommand]
    private async Task ExportFile() {
        if (!CanExport) return;

        Window? window = Global.Window;
        if (window == null) return;

        string extension = Version == InputFileVersion.V2 ? ".upm2" : ".txt";

        try {
            FilePickerSaveOptions options = new() {
                Title = "Export input file",
                SuggestedFileName = Version == InputFileVersion.V2 ? "input.upm2" : "input.txt",
                DefaultExtension = extension.TrimStart('.'),
                FileTypeChoices = [
                    new FilePickerFileType(Version == InputFileVersion.V2 ? "Version 2 file" : "Version 1 file") {
                        Patterns = ["*" + extension]
                    }
                ]
            };

            var target = await window.StorageProvider.SaveFilePickerAsync(options);
            if (target == null) return;

            string path = target.Path.LocalPath;
            if (!path.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) path += extension;

            InputFile.ParseText(PreviewText, Version);
            File.WriteAllText(path, PreviewText);

            IsDirty = false;
            ExportMessage = "Exported to " + path;
        } catch (Exception ex) {
            ExportMessage = "Could not export the file: " + ex.Message;
        }
    }

    [RelayCommand]
    private async Task GoBack() {
        if (IsDirty) {
            bool leave = await ConfirmPopup.Confirm(Global.Window,
                "Leaving the creator discards your changes. Export the file first if you want to keep them.",
                "Leave", "Stay");

            if (!leave) return;
        }

        MainViewModel.ChangeToHome();
    }

    partial void OnCodeTextChanged(string value) {
        if (_suppressContent) return;

        CodeValid = false;
        CodeStatus = "Checking the code...";
        _codeTimer.Stop();
        _codeTimer.Start();

        OnContentChanged();
    }

    partial void OnEnergyIdleChanged(int value) =>
        EnergyChanged(value, v => EnergyIdle = v, v => EnergyIdleSlider = v);

    partial void OnEnergyMoveChanged(int value) =>
        EnergyChanged(value, v => EnergyMove = v, v => EnergyMoveSlider = v);

    partial void OnEnergyRotateChanged(int value) =>
        EnergyChanged(value, v => EnergyRotate = v, v => EnergyRotateSlider = v);

    partial void OnEnergyMineHereChanged(int value) =>
        EnergyChanged(value, v => EnergyMineHere = v, v => EnergyMineHereSlider = v);

    partial void OnEnergyDrillGoldChanged(int value) =>
        EnergyChanged(value, v => EnergyDrillGold = v, v => EnergyDrillGoldSlider = v);

    partial void OnEnergyDrillRockChanged(int value) =>
        EnergyChanged(value, v => EnergyDrillRock = v, v => EnergyDrillRockSlider = v);

    partial void OnEnergyPlaceSupportChanged(int value) =>
        EnergyChanged(value, v => EnergyPlaceSupport = v, v => EnergyPlaceSupportSlider = v);

    partial void OnEnergyIdleSliderChanged(int value) => EnergySliderChanged(value, v => EnergyIdle = v);

    partial void OnEnergyMoveSliderChanged(int value) => EnergySliderChanged(value, v => EnergyMove = v);

    partial void OnEnergyRotateSliderChanged(int value) => EnergySliderChanged(value, v => EnergyRotate = v);

    partial void OnEnergyMineHereSliderChanged(int value) => EnergySliderChanged(value, v => EnergyMineHere = v);

    partial void OnEnergyDrillGoldSliderChanged(int value) => EnergySliderChanged(value, v => EnergyDrillGold = v);

    partial void OnEnergyDrillRockSliderChanged(int value) => EnergySliderChanged(value, v => EnergyDrillRock = v);

    partial void OnEnergyPlaceSupportSliderChanged(int value) => EnergySliderChanged(value, v => EnergyPlaceSupport = v);

    partial void OnRockDrillChanged(int value) => DrillChanged(RockDrill, clamped => RockDrill = clamped, value);

    partial void OnGoldDrillChanged(int value) => DrillChanged(GoldDrill, clamped => GoldDrill = clamped, value);

    private void EnergyChanged(int value, Action<int> apply, Action<int> setSlider) {
        if (_syncingEnergy) return;

        if (value < 0 || value > EditorPageViewModel.PowerValueMaximum) {
            apply(ClampEnergy(value));
            return;
        }

        _syncingEnergy = true;
        setSlider(Math.Min(value, EditorPageViewModel.PowerSliderMaximum));
        _syncingEnergy = false;

        OnContentChanged();
    }

    private void EnergySliderChanged(int value, Action<int> apply) {
        if (_syncingEnergy) return;

        _syncingEnergy = true;
        apply(Math.Clamp(value, 0, EditorPageViewModel.PowerSliderMaximum));
        _syncingEnergy = false;

        OnContentChanged();
    }

    private void DrillChanged(int current, Action<int> apply, int value) {
        int clamped = Math.Clamp(value, InputFile.DrillDurabilityMinimum, InputFile.DrillDurabilityMaximum);
        if (clamped != current) {
            apply(clamped);
            return;
        }

        OnContentChanged();
    }

    private void OnContentChanged() {
        if (_suppressContent) return;

        IsDirty = true;
        RefreshComputed();
    }

    private void ValidateCodeNow() {
        Compiler.SyntaxIssue? issue = Compiler.ValidateSyntax(SplitValidationCode(CodeText));

        if (issue == null) {
            CodeValid = true;
            CodeStatus = "The code is syntactically correct.";
        } else {
            CodeValid = false;
            CodeStatus = "Line " + issue.Line + ": " + issue.Message;
        }

        RefreshComputed();
    }

    private void RefreshComputed() {
        PreviewText = BuildPreviewText();
        EvaluateExport();
    }

    private string BuildPreviewText() {
        var file = new InputFile {
            Version = Version,
            Height = MapHeight,
            Width = MapWidth
        };

        if (Version == InputFileVersion.V2) {
            file.EnergyCosts.AddRange(new PowerConfig(
                EnergyIdle, EnergyMove, EnergyRotate,
                EnergyDrillGold, EnergyDrillRock, EnergyMineHere,
                EnergyPlaceSupport).ToValues());
            file.Batteries.AddRange(Batteries.Select(battery => battery.Size));
            file.RockDrillDurability.Add(RockDrill);
            file.GoldDrillDurability.Add(GoldDrill);
        }

        for (int row = 0; row < MapHeight; row++)
            file.MapRows.Add(new string(Enumerable.Range(0, MapWidth).Select(col => _cells[row, col]).ToArray()));

        file.CodeLines.AddRange(SplitCode(CodeText));

        return file.Serialize();
    }

    private static List<string> SplitCode(string text) {
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').ToList();

        while (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);

        return lines;
    }

    private static List<string> SplitValidationCode(string text) {
        return SplitCode(text.Replace("(", "( ").Replace(")", " )"));
    }

    private void EvaluateExport() {
        string? reason = null;

        if (Version == InputFileVersion.V2) {
            if (Batteries.Count == 0)
                reason = "Version 2 needs at least one battery.";
            else if (Batteries.Any(battery =>
                         battery.Size < InputFile.BatterySizeMinimum ||
                         battery.Size > InputFile.BatterySizeMaximum))
                reason = "A battery size is outside the supported range.";
            else if (new[] { EnergyIdle, EnergyMove, EnergyRotate, EnergyMineHere, EnergyDrillGold, EnergyDrillRock, EnergyPlaceSupport }
                     .Any(value => value < 0 || value > EditorPageViewModel.PowerValueMaximum))
                reason = "An action energy cost is outside the supported range.";
            else if (RockDrill < InputFile.DrillDurabilityMinimum || RockDrill > InputFile.DrillDurabilityMaximum ||
                     GoldDrill < InputFile.DrillDurabilityMinimum || GoldDrill > InputFile.DrillDurabilityMaximum)
                reason = "A drill durability is outside the supported range.";
        }

        if (reason == null && !MapValid) reason = MapMessage;
        if (reason == null && !CodeValid) reason = CodeStatus;

        if (reason == null) {
            try {
                InputFile.ParseText(PreviewText, Version);
            } catch (Exception) {
                reason = "The generated file would not load in the program.";
            }
        }

        CanExport = reason == null;
        ExportMessage = reason ?? "Ready to export.";
    }
}
