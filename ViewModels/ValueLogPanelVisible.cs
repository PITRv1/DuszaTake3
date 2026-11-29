using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Minescript;

namespace DuszaTake3.ViewModels;

public partial class EditorPageViewModel : ViewModelBase
{
    const int MENUMAXSIZE = 350;
    const int BLOCKMENUWIDTH = 390;
    const int MENUMINSIZE = 50;
    const int OUTPUTMAXSIZE = MENUMAXSIZE / 2;

    public const int OutputMenuMinimum = 80;
    public const int OutputMenuMaximum = 420;

    public BlockEditorViewModel Editor { get; }

    public StatisticsViewModel Statistics { get; } = new();

    [ObservableProperty]
    public partial bool BlockMenuVisibility { get; set; } = true;

    [ObservableProperty]
    public partial int BlockMenuWidth { get; set; } = BLOCKMENUWIDTH;


    [ObservableProperty]
    public partial bool OutputMenuVisibility { get; set; } = true;

    [ObservableProperty]
    public partial int OutputMenuHeight { get; set; } = OUTPUTMAXSIZE;


    [ObservableProperty]
    public partial bool RobotMenuVisibility { get; set; } = true;

    [ObservableProperty]
    public partial int RobotMenuWidth { get; set; } = MENUMAXSIZE;

    [ObservableProperty]
    public partial bool ToolbarLabelsVisible { get; set; } = true;


    [ObservableProperty]
    public partial bool CodeViewVisibility { get; set; } = false;

    [ObservableProperty]
    public partial bool BlockViewVisibility { get; set; } = true;

    // The panel stays hidden until a run has produced values, so it starts collapsed and unavailable.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValueLogPanelVisible))]
    [NotifyPropertyChangedFor(nameof(ValueLogToggleVisible))]
    public partial bool ValueLogVisibility { get; set; } = false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValueLogPanelVisible))]
    [NotifyPropertyChangedFor(nameof(ValueLogToggleVisible))]
    public partial bool ValueLogAvailable { get; set; } = false;

    public bool ValueLogPanelVisible => ValueLogAvailable && ValueLogVisibility;

    public bool ValueLogToggleVisible => ValueLogAvailable && !ValueLogVisibility;

    [ObservableProperty]
    public partial string CodeViewCode { get; set; } = "";

    [ObservableProperty]
    public partial int StepSpeed { get; set; } = 100;

    [ObservableProperty]
    public partial bool SlowRunEnabled { get; set; } = false;


    // True while the loaded file has no power configuration of its own.
    [ObservableProperty]
    public partial bool PowerConfigMissing { get; set; } = false;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveConfigCommand))]
    public partial int EmptyRunValue { get; set; } = 0;        // Üres járat

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveConfigCommand))]
    public partial int MoveValue { get; set; } = 0;            // Mozgás

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveConfigCommand))]
    public partial int TurnValue { get; set; } = 0;            // Forgás

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveConfigCommand))]
    public partial int MiningValue { get; set; } = 0;          // Bányászás

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveConfigCommand))]
    public partial int DrillingValue { get; set; } = 0;        // Fúrás

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveConfigCommand))]
    public partial int DrillBitReplaceValue { get; set; } = 0; // Fúrófej kicserélése

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveConfigCommand))]
    public partial int SupportPlaceValue { get; set; } = 0;    // Támaszték lerakása

    [ObservableProperty]
    public partial int EmptyRunSlider { get; set; } = 0;

    [ObservableProperty]
    public partial int MoveSlider { get; set; } = 0;

    [ObservableProperty]
    public partial int TurnSlider { get; set; } = 0;

    [ObservableProperty]
    public partial int MiningSlider { get; set; } = 0;

    [ObservableProperty]
    public partial int DrillingSlider { get; set; } = 0;

    [ObservableProperty]
    public partial int DrillBitReplaceSlider { get; set; } = 0;

    [ObservableProperty]
    public partial int SupportPlaceSlider { get; set; } = 0;

    partial void OnEmptyRunValueChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        EmptyRunSlider = Math.Min(value, PowerSliderMaximum);
        _syncingPowerSlider = false;
    }

    partial void OnEmptyRunSliderChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        EmptyRunValue = value;
        _syncingPowerSlider = false;
    }

    partial void OnMoveValueChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        MoveSlider = Math.Min(value, PowerSliderMaximum);
        _syncingPowerSlider = false;
    }

    partial void OnMoveSliderChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        MoveValue = value;
        _syncingPowerSlider = false;
    }

    partial void OnTurnValueChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        TurnSlider = Math.Min(value, PowerSliderMaximum);
        _syncingPowerSlider = false;
    }

    partial void OnTurnSliderChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        TurnValue = value;
        _syncingPowerSlider = false;
    }

    partial void OnMiningValueChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        MiningSlider = Math.Min(value, PowerSliderMaximum);
        _syncingPowerSlider = false;
    }

    partial void OnMiningSliderChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        MiningValue = value;
        _syncingPowerSlider = false;
    }

    partial void OnDrillingValueChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        DrillingSlider = Math.Min(value, PowerSliderMaximum);
        _syncingPowerSlider = false;
    }

    partial void OnDrillingSliderChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        DrillingValue = value;
        _syncingPowerSlider = false;
    }

    partial void OnDrillBitReplaceValueChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        DrillBitReplaceSlider = Math.Min(value, PowerSliderMaximum);
        _syncingPowerSlider = false;
    }

    partial void OnDrillBitReplaceSliderChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        DrillBitReplaceValue = value;
        _syncingPowerSlider = false;
    }

    partial void OnSupportPlaceValueChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        SupportPlaceSlider = Math.Min(value, PowerSliderMaximum);
        _syncingPowerSlider = false;
    }

    partial void OnSupportPlaceSliderChanged(int value) {
        if (_syncingPowerSlider) return;
        _syncingPowerSlider = true;
        SupportPlaceValue = value;
        _syncingPowerSlider = false;
    }

    public ObservableCollection<ConsoleEntry> OutputLogs { get; set; } = new();
    public ObservableCollection<StackPanel> CodeLines { get; set; } = new();

    // The program text that is currently shown in the text view / loaded into the compiler.
    private List<string>? _programLines;
    // How many compiler log entries have already been shown in the UI.
    private int _loadedLogCount = 0;
    // Index (0-based) of the text-view line that is currently highlighted, -1 if none.
    private int _highlightedLine = -1;
    // A step-by-step session is in progress.
    private bool _stepping = false;
    // An automatic run is in progress.
    private bool _running = false;

    // The three power value sets: the defaults of this session, the values last saved, and the values
    // the menu shows right now. They are kept apart so a reset or a save cannot mix them up.
    private PowerConfig? _defaultPowerValues;
    private PowerConfig _savedPowerValues = new();

    public const int PowerSliderMaximum = PowerConfig.SliderMaximum;
    public const int PowerValueMaximum = PowerConfig.InputMaximum;
    private bool _syncingPowerSlider;

    public static EditorPageViewModel? editorPageViewModelInstance;
    public EditorPageViewModel() {
        editorPageViewModelInstance = this;
        Editor = new BlockEditorViewModel(Global.CodeData);
        Editor.Edited += RefreshBlockCode;
        LoadPowerValues();
    }

    private bool CanCheckWall() => Global.HasInput && Global.compilerInstance?.GetRobot() != null;

    [RelayCommand(CanExecute = nameof(CanCheckWall))]
    private void CheckWall() => Global.compilerInstance?.ManualCheckWall();

    private void RefreshBlockCode() {
        if (_stepping || _running) return;

        _programLines = new List<string>(Editor.GetCode());
        LoadCodeToTextView();
    }

    private void LoadPowerValues() {
        PowerConfig? loaded = Global.powerConfigInstance;

        PowerConfigMissing = loaded == null;
        _defaultPowerValues = loaded?.Copy();
        _savedPowerValues = loaded?.Copy() ?? new PowerConfig();

        ApplyPowerValues(loaded ?? new PowerConfig());
    }

    private PowerConfig CurrentPowerValues() => new(
        EmptyRunValue, MoveValue, TurnValue, MiningValue, DrillingValue, DrillBitReplaceValue, SupportPlaceValue);

    private void ApplyPowerValues(PowerConfig values) {
        EmptyRunValue = Math.Clamp(values.Idle, 0, PowerValueMaximum);
        MoveValue = Math.Clamp(values.Movement, 0, PowerValueMaximum);
        TurnValue = Math.Clamp(values.Rotation, 0, PowerValueMaximum);
        MiningValue = Math.Clamp(values.Mining, 0, PowerValueMaximum);
        DrillingValue = Math.Clamp(values.Drilling, 0, PowerValueMaximum);
        DrillBitReplaceValue = Math.Clamp(values.DrillSwitch, 0, PowerValueMaximum);
        SupportPlaceValue = Math.Clamp(values.PlaceSupport, 0, PowerValueMaximum);
    }

    // Text view: one numbered row per program line. The code itself is a SelectableTextBlock,
    // so it can be selected with the mouse and copied with Ctrl+C or the right-click menu.
    private const double CodeFontSize = 18;

    private void LoadCodeToTextView() {
        CodeLines.Clear();
        _highlightedLine = -1;

        if (_programLines == null) return;

        for (int i = 0; i < _programLines.Count; i++) {
            string line = _programLines[i];

            var stackPanel = new StackPanel {
                Orientation = Avalonia.Layout.Orientation.Horizontal
            };

            var lineNumber = new TextBlock {
                Text = (i + 1).ToString(),
                FontSize = CodeFontSize,
                FontWeight = FontWeight.Bold,
                Foreground = UIHelper.CreateColorBrush("#fafcff"),
                TextAlignment = TextAlignment.Right,
                Width = 44,
                Margin = new Avalonia.Thickness(0, 0, 12, 0)
            };

            var codeBlock = new SelectableTextBlock {
                Text = line,
                FontSize = CodeFontSize,
                FontWeight = FontWeight.UltraBold
            };

            var copyItem = new MenuItem { Header = "Copy" };
            copyItem.Click += (_, _) => codeBlock.Copy();
            codeBlock.ContextMenu = new ContextMenu { ItemsSource = new object[] { copyItem } };

            stackPanel.Children.Add(lineNumber);
            stackPanel.Children.Add(codeBlock);

            switch (line.Trim().Split(" ")[0]) {
                case "set":
                    codeBlock.Foreground = UIHelper.CreateColorBrush("#00304d");
                    break;
                case "if":
                case "else":
                case "while":
                    codeBlock.Foreground = UIHelper.CreateColorBrush("#6810c7");
                    break;
                default:
                    codeBlock.Foreground = UIHelper.CreateColorBrush("#aa5709");
                    break;
            }

            CodeLines.Add(stackPanel);
        }
    }

    // Shows every compiler log entry that has not been shown yet: highlights the executed line
    // (text view and block view) and marks runtime errors.
    private void TraceOutput() {
        Compiler? compiler = Global.compilerInstance;
        if (compiler == null) return;

        IReadOnlyList<string> data = compiler.LogLines;

        for (; _loadedLogCount < data.Count; _loadedLogCount++) {
            string entry = data[_loadedLogCount];
            if (string.IsNullOrEmpty(entry) || entry == "EOR") continue;

            string[] parts = entry.Split(' ');

            // "INSTRUCTION_COUNT_LIMIT_EXCEEDED" is the only log entry without a line number
            if (!int.TryParse(parts[0], out int lineNumber)) {
                ShowError(_highlightedLine >= 0 ? _highlightedLine + 1 : CodeLines.Count, entry);
                continue;
            }

            ShowCurrentLine(lineNumber);
            Editor.ShowLine(lineNumber);

            string lastElement = parts[^1];
            if (lastElement.StartsWith("E_")) {
                ShowError(lineNumber, lastElement);
            }
        }
    }

    // lineNumber is 1-based
    private void ShowCurrentLine(int lineNumber) {
        ResetCurrentLineColor();

        int index = lineNumber - 1;
        if (index < 0 || index >= CodeLines.Count) return;

        CodeLines[index].Background = UIHelper.CreateColorBrush("#99ffcc");
        _highlightedLine = index;
    }

    private void ResetCurrentLineColor() {
        if (_highlightedLine >= 0 && _highlightedLine < CodeLines.Count)
            CodeLines[_highlightedLine].Background = UIHelper.CreateColorBrush(Colors.Transparent);

        _highlightedLine = -1;
    }

    // lineNumber is 1-based
    private void ShowError(int lineNumber, string message) {
        Editor.MarkError(lineNumber);

        if (lineNumber < 1 || lineNumber > CodeLines.Count) return;

        var errorBlock = new TextBlock {
            Text = message,
            FontSize = CodeFontSize,
            Margin = new Avalonia.Thickness(10, 0, 0, 0),
            FontWeight = FontWeight.Bold,
            Foreground = UIHelper.CreateColorBrush(Colors.White),
            Background = UIHelper.CreateColorBrush(Colors.Red)
        };

        CodeLines[lineNumber - 1].Children.Add(errorBlock);
    }

    // Takes the program from the block editor, loads it into the compiler and resets the robot.
    private void LoadProgram(Compiler compiler) {
        Editor.ClearMarks();

        _programLines = new List<string>(Editor.GetCode());
        LoadCodeToTextView();

        compiler.LoadLines(_programLines);
        compiler.StartRun();      // also resets the map, the robot and the variables, and clears the log

        _loadedLogCount = 0;
    }

    private void ReportRunEnd(Compiler compiler) {
        if (compiler.ManualMode) {
            PushLogMessage("Program interrupted by manual control", ConsoleLogType.Run);
            return;
        }

        if (compiler.LastError != null) PushLogMessage("Error: " + compiler.LastError, ConsoleLogType.Error);
        PushLogMessage("Program finished", ConsoleLogType.Run);
    }

    [RelayCommand]
    private async Task RunBlockCode() {
        Compiler? compiler = Global.compilerInstance;
        if (compiler == null || _running) return;

        _running = true;
        _stepping = false;

        try {
            LoadProgram(compiler);

            PushLogMessage("Automatic run started", ConsoleLogType.Run);
            if (SlowRunEnabled) PushLogMessage("Set running speed to " + StepSpeed + "ms", ConsoleLogType.Run);

            int steps = 0;
            while (!compiler.Finished) {
                compiler.Step();

                if (SlowRunEnabled) await Task.Delay(StepSpeed);
                else if (++steps % 25 == 0) await Task.Delay(1);   // keep the window responsive
            }

            // "Slow run, no tracing" shows no line highlighting; the normal run shows where it ended.
            // A run that ended on an error is always traced, so the failing line and block are marked
            // the same way a step-by-step run marks them.
            if (!compiler.ManualMode && (!SlowRunEnabled || compiler.LastError != null)) TraceOutput();

            ReportRunEnd(compiler);
        } finally {
            _running = false;
        }
    }

    [RelayCommand]
    private void StepRunBlockCode() {
        Compiler? compiler = Global.compilerInstance;
        if (compiler == null || _running) return;

        // First press (or the previous run is over / was interrupted): load the current blocks
        if (!_stepping || compiler.Finished) {
            LoadProgram(compiler);
            _stepping = true;

            PushLogMessage("Step-by-step run started", ConsoleLogType.Run);
            compiler.Step();   // moves to the first line without executing anything
        }

        if (!compiler.Finished) compiler.Step();   // executes exactly one program line

        TraceOutput();

        if (compiler.Finished) {
            _stepping = false;
            ReportRunEnd(compiler);
        }
    }

    [RelayCommand]
    private void ShowOrHideCodeView(string yesOrNo) {
        if (yesOrNo == "yes") {
            CodeViewVisibility = true;
            BlockViewVisibility = false;

            // While a run is in progress the text view must keep showing the program that is running.
            // Otherwise refresh it, but only when the blocks changed (keeps trace highlighting / errors).
            if (!_stepping && !_running) {
                string[] code = Editor.GetCode();
                if (_programLines == null || !code.SequenceEqual(_programLines)) {
                    _programLines = new List<string>(code);
                    LoadCodeToTextView();
                }
            }
        } else {
            CodeViewVisibility = false;
            BlockViewVisibility = true;
        }
    }

    [RelayCommand]
    private void HideOrShowMenu(string menuName) {
        switch (menuName) {
            case "block":
                BlockMenuVisibility = !BlockMenuVisibility;
                BlockMenuWidth = BlockMenuVisibility ? BLOCKMENUWIDTH : MENUMINSIZE;
                break;
            case "output":
                OutputMenuVisibility = !OutputMenuVisibility;
                OutputMenuHeight = OutputMenuVisibility ? OUTPUTMAXSIZE : MENUMINSIZE;
                break;
            case "robot":
                RobotMenuVisibility = !RobotMenuVisibility;
                RobotMenuWidth = RobotMenuVisibility ? MENUMAXSIZE : MENUMINSIZE;
                break;
            case "value":
                ValueLogVisibility = !ValueLogVisibility;
                break;
        }
    }

    [RelayCommand]
    private void LoadDefaultPowerConfig() {
        PowerConfig defaults = PowerConfig.CreateDefault();

        Global.UseDefaultPowerConfig();

        _defaultPowerValues = defaults;
        PowerConfigMissing = false;
        ApplyPowerValues(defaults);
        ResetToDefaultCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanResetToDefault))]
    private void ResetToDefault() {
        if (_defaultPowerValues == null) return;
        ApplyPowerValues(_defaultPowerValues);
    }

    private bool CanResetToDefault() => _defaultPowerValues != null;

    [RelayCommand(CanExecute = nameof(CanSaveConfig))]
    private void SaveConfig() {
        _savedPowerValues = CurrentPowerValues();
        Global.SavePowerConfig(_savedPowerValues);

        // The saved values are the current ones now, so there is nothing left to save.
        SaveConfigCommand.NotifyCanExecuteChanged();

        PushLogMessage("Idle: " + EmptyRunValue, ConsoleLogType.Config);
        PushLogMessage("Movement: " + MoveValue, ConsoleLogType.Config);
        PushLogMessage("Rotattion: " + TurnValue, ConsoleLogType.Config);
        PushLogMessage("Mining: " + MiningValue, ConsoleLogType.Config);
        PushLogMessage("Drilling: " + DrillingValue, ConsoleLogType.Config);
        PushLogMessage("Drillhead: " + DrillBitReplaceValue, ConsoleLogType.Config);
        PushLogMessage("Support: " + SupportPlaceValue, ConsoleLogType.Config);
    }

    // Saving is only worth it while the menu differs from what was saved last, not from the defaults.
    private bool CanSaveConfig() => !CurrentPowerValues().Equals(_savedPowerValues);

    public void PushLogMessage(string message, ConsoleLogType type = ConsoleLogType.Info) {
        OutputLogs.Add(new ConsoleEntry(message, type));
    }

    [RelayCommand]
    public void RunClearConsole() {
        OutputLogs.Clear();
    }
}
