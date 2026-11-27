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
    public ObservableCollection<BlockNode> Palette { get; } = new();

    public BlockEditorViewModel(string[] code) {
        Program = BlockCodec.Parse(code);

        Palette.Add(new SetBlock());
        Palette.Add(new IfBlock());
        Palette.Add(new IfBlock(null, true));
        Palette.Add(new WhileBlock());
        Palette.Add(new StepBlock());
        Palette.Add(new TurnBlock());
        Palette.Add(new MineBlock());
        Palette.Add(new PrintBlock());
        Palette.Add(new DrillBlock());
        Palette.Add(new PlaceBlock());
        Palette.Add(new ChangeBatteryBlock());
        Palette.Add(new ListAddBlock());
        Palette.Add(new ListRemoveBlock());
        Palette.Add(new ListRemoveAtBlock());
        Palette.Add(new ListInsertBlock());
        Palette.Add(new ListReplaceBlock());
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