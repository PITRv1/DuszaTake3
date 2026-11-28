using CommunityToolkit.Mvvm.ComponentModel;
using DuszaTake3.Blocks;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace DuszaTake3.ViewModels;

public partial class BlockEditorViewModel : ObservableObject
{
    private List<CodeLine> _lines = new();
    private BlockNode? _running;

    public BlockSlot Program { get; private set; }
    public ObservableCollection<PaletteGroup> PaletteGroups { get; } = new();

    public BlockEditorViewModel(string[] code) {
        Program = BlockCodec.Parse(code);

        AddGroup("Control flow", new IfBlock(), new IfBlock(null, true), new WhileBlock());
        AddGroup("Variables", new SetBlock());
        AddGroup("Movement and actions", new StepBlock(), new TurnBlock(), new MineBlock(), new PrintBlock(),
            new DrillBlock(), new PlaceBlock(), new ChangeBatteryBlock());
        AddGroup("Lists", new ListAddBlock(), new ListRemoveBlock(), new ListRemoveAtBlock(),
            new ListInsertBlock(), new ListReplaceBlock());
        AddGroup("Expressions",
            new ExprBlock("value", ValueExpr.Raw("5")),
            new ExprBlock("not", new ValueExpr { Kind = ValueKind.Unary, Operator = "not" }),
            new ExprBlock("a + b", new ValueExpr { Kind = ValueKind.Binary }),
            new ExprBlock("item of", new ValueExpr { Kind = ValueKind.ListItem }),
            new ExprBlock("length of", new ValueExpr { Kind = ValueKind.ListLength }),
            new ExprBlock("contains", new ValueExpr { Kind = ValueKind.ListContains }),
            new ExprBlock("pick random", new ValueExpr { Kind = ValueKind.PickRandom }));
        AddGroup("Function", new FunctionBlock(), new CallBlock(), new ArgumentBlock());
    }

    private void AddGroup(string title, params BlockNode[] blocks) {
        var group = new PaletteGroup(title);

        foreach (BlockNode block in blocks) group.Items.Add(block);
        PaletteGroups.Add(group);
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