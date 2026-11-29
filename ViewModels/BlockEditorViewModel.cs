using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DuszaTake3.Blocks;
using DuszaTake3.Views;

namespace DuszaTake3.ViewModels;

public partial class BlockEditorViewModel : ObservableObject
{
    private const int EditGroupDelay = 400;

    private readonly BlockHistory _history;
    private List<CodeLine> _lines = new();
    private BlockNode? _running;
    private BlockNode? _clipboard;
    private BlockSlot _program;
    private DispatcherTimer? _editTimer;

    public BlockSlot Program {
        get => _program;
        private set => SetProperty(ref _program, value);
    }
    public ObservableCollection<PaletteGroup> PaletteGroups { get; } = new();

    public event Action? Edited;

    [ObservableProperty]
    public partial BlockNode? SelectedBlock { get; set; }

    public BlockEditorViewModel(string[] code) {
        _program = BlockCodec.Parse(code);
        _history = new BlockHistory(_program, null);

        AddGroup("Control flow", new IfBlock(), new IfBlock(null, true), new WhileBlock());
        AddGroup("Variables", new SetBlock());
        AddGroup("Expressions",
            new ExprBlock("value", ValueExpr.Raw("5")),
            new ExprBlock("not", new ValueExpr { Kind = ValueKind.Unary, Operator = "not" }),
            new ExprBlock("a + b", new ValueExpr { Kind = ValueKind.Binary }),
            new ExprBlock("item of", new ValueExpr { Kind = ValueKind.ListItem }),
            new ExprBlock("length of", new ValueExpr { Kind = ValueKind.ListLength }),
            new ExprBlock("contains", new ValueExpr { Kind = ValueKind.ListContains }),
            new ExprBlock("pick random", new ValueExpr { Kind = ValueKind.PickRandom }),
            new ExprBlock("checkWall", new ValueExpr { Kind = ValueKind.CheckWall }));
        AddGroup("Movement and actions", new StepBlock(), new TurnBlock(), new MineBlock(), new PrintBlock(),
            new DrillBlock(), new PlaceBlock(), new ChangeBatteryBlock());
        AddGroup("Lists", new ListBlock(), new ListAddBlock(), new ListRemoveBlock(), new ListRemoveAtBlock(),
            new ListInsertBlock(), new ListReplaceBlock());
        AddGroup("Function", new FunctionBlock(), new CallBlock(), new ArgumentBlock());
    }

    private void AddGroup(string title, params BlockNode[] blocks) {
        var group = new PaletteGroup(title);

        foreach (BlockNode block in blocks) group.Items.Add(block);
        PaletteGroups.Add(group);
    }

    public void Select(BlockNode? node) => SelectedBlock = node;

    public void PruneSelection() {
        if (SelectedBlock?.ParentSlot == null) SelectedBlock = null;
    }

    partial void OnSelectedBlockChanged(BlockNode? oldValue, BlockNode? newValue) {
        if (oldValue != null) oldValue.IsSelected = false;
        if (newValue != null) newValue.IsSelected = true;

        _history.SyncSelection(Program, BlockHistory.PathOf(newValue));

        CopyBlockCommand.NotifyCanExecuteChanged();
        PasteBlockCommand.NotifyCanExecuteChanged();
        DuplicateBlockCommand.NotifyCanExecuteChanged();
        DeleteBlockCommand.NotifyCanExecuteChanged();
    }

    public void CommitHistory() {
        if (_history.Record(Program, BlockHistory.PathOf(SelectedBlock))) NotifyHistoryCommands();
    }

    public void NoteEdit() {
        if (_editTimer == null) {
            _editTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(EditGroupDelay) };
            _editTimer.Tick += (_, _) => {
                _editTimer?.Stop();
                CommitHistory();
                NotifyHistoryCommands();
            };
        }

        _editTimer.Stop();
        _editTimer.Start();
        NotifyHistoryCommands();
    }

    private bool CanUndo() => _history.CanUndo || (_editTimer?.IsEnabled ?? false);

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo() {
        _editTimer?.Stop();
        CommitHistory();

        BlockHistory.Entry? entry = _history.Undo(Program, BlockHistory.PathOf(SelectedBlock));
        if (entry == null) return;

        Apply(entry);
    }

    private bool CanRedo() => _history.CanRedo;

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo() {
        _editTimer?.Stop();
        CommitHistory();

        BlockHistory.Entry? entry = _history.Redo(Program, BlockHistory.PathOf(SelectedBlock));
        if (entry == null) return;

        Apply(entry);
    }

    private bool CanClearAll() => Program.Items.Count > 0;

    [RelayCommand(CanExecute = nameof(CanClearAll))]
    private async Task ClearAll() {
        if (Program.Items.Count == 0) return;
        if (!await ConfirmPopup.Confirm(Global.Window, "Do you really want to remove every block? It can be restored with Undo.",
                "Clear all", "Cancel")) return;

        ClearAllBlocks();
    }

    public void ClearAllBlocks() {
        _editTimer?.Stop();
        CommitHistory();

        while (Program.Items.Count > 0) BlockOps.Remove(Program.Items[0]);

        SelectedBlock = null;
        NotifyEdited();
    }

    private void Apply(BlockHistory.Entry entry) {
        SelectedBlock = null;
        Program = entry.Root;
        ClearMarks();
        Select(BlockHistory.Find(Program, entry.SelectionPath));

        Edited?.Invoke();
        NotifyHistoryCommands();
    }

    private void NotifyHistoryCommands() {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
        ClearAllCommand.NotifyCanExecuteChanged();
    }

    private void NotifyEdited() {
        Edited?.Invoke();
        CommitHistory();
    }

    private bool CanCopyBlock() => SelectedBlock != null;

    [RelayCommand(CanExecute = nameof(CanCopyBlock))]
    private void CopyBlock() {
        if (SelectedBlock == null) return;

        _clipboard = BlockNode.DeepClone(SelectedBlock);
        PasteBlockCommand.NotifyCanExecuteChanged();
    }

    private bool CanPasteBlock() => SelectedBlock != null && _clipboard != null;

    [RelayCommand(CanExecute = nameof(CanPasteBlock))]
    private void PasteBlock() {
        if (_clipboard == null) return;

        InsertBelowSelected(BlockNode.DeepClone(_clipboard));
    }

    private bool CanDuplicateBlock() => SelectedBlock != null;

    [RelayCommand(CanExecute = nameof(CanDuplicateBlock))]
    private void DuplicateBlock() {
        if (SelectedBlock == null) return;

        InsertBelowSelected(BlockNode.DeepClone(SelectedBlock));
    }

    private bool CanDeleteBlock() => SelectedBlock?.ParentSlot != null;

    [RelayCommand(CanExecute = nameof(CanDeleteBlock))]
    private void DeleteBlock() {
        BlockNode? selected = SelectedBlock;
        if (selected?.ParentSlot == null) return;

        BlockOps.Remove(selected);
        SelectedBlock = null;
        NotifyEdited();
    }

    private void InsertBelowSelected(BlockNode copy) {
        BlockNode? selected = SelectedBlock;
        BlockSlot? slot = selected?.ParentSlot;
        if (selected == null || slot == null) return;

        int index = slot.Items.IndexOf(selected);
        index = index < 0 ? slot.Items.Count : index + 1;

        if (!BlockOps.Insert(copy, slot, index)) return;

        SelectedBlock = copy;
        NotifyEdited();
    }

    public string[] GetCode() {
        _lines = BlockCodec.Write(Program);
        return BlockCodec.ToText(Program);
    }

    // Highlights the block that produced the given (1-based) program line; 0 clears the highlight.
    public void ShowLine(int logLine) {
        if (_running != null) _running.IsRunning = false;
        _running = null;

        if (logLine < 1 || logLine > _lines.Count) return;

        _running = _lines[logLine - 1].Node;
        ExpandAncestors(_running);
        _running.IsRunning = true;
    }

    // Marks the block of the given (1-based) program line as the one that raised a runtime error.
    public void MarkError(int logLine) {
        if (logLine < 1 || logLine > _lines.Count) return;

        BlockNode node = _lines[logLine - 1].Node;
        ExpandAncestors(node);
        node.HasError = true;
    }

    // A collapsed block would hide the trace or the error, so the block and everything around it expand.
    private static void ExpandAncestors(BlockNode node) {
        node.IsCollapsed = false;

        BlockNode? owner = node.ParentSlot?.Owner;

        while (owner != null) {
            owner.IsCollapsed = false;
            owner = owner.ParentSlot?.Owner;
        }
    }

    // Removes the running / error highlighting from every block (called before a new run).
    public void ClearMarks() {
        _running = null;
        ClearSlot(Program);
    }

    private static void ClearSlot(BlockSlot slot) {
        foreach (BlockNode node in slot.Items) {
            node.IsRunning = false;
            node.HasError = false;
            foreach (BlockSlot child in node.Slots) ClearSlot(child);
        }
    }
}

public partial class PaletteGroup : ObservableObject
{
    public string Title { get; }
    public ObservableCollection<BlockNode> Items { get; } = new();

    [ObservableProperty]
    public partial bool IsExpanded { get; set; } = true;

    public PaletteGroup(string title) {
        Title = title;
    }
}
