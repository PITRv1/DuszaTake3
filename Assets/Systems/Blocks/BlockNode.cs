using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DuszaTake3.Blocks;

public enum BlockKind { Step, Turn, Mine, Print, Set, If, While, Drill, Change, Place, ChangeBattery, ListAdd, ListRemove, ListRemoveAt, ListInsert, ListReplace, Expression, Argument, Function, Call, List }
public enum ValueKind { Simple, Unary, Binary, ListItem, ListLength, ListContains, PickRandom, CheckWall, Call, List }

public readonly record struct CodeLine(int Number, string Text, BlockNode Node);

public abstract partial class BlockNode : ObservableObject
{
    public Guid Id { get; } = Guid.NewGuid();
    public BlockSlot? ParentSlot { get; internal set; }

    public abstract BlockKind Kind { get; }
    public abstract string Header { get; }
    public abstract BlockNode Clone();

    public virtual IReadOnlyList<BlockSlot> Slots => Array.Empty<BlockSlot>();
    public bool IsControl => Slots.Count > 0;

    [ObservableProperty]
    public partial bool IsRunning { get; set; }

    [ObservableProperty]
    public partial bool HasError { get; set; }

    [ObservableProperty]
    public partial bool IsDragging { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial bool DropBefore { get; set; }

    [ObservableProperty]
    public partial bool IsCollapsed { get; set; }

    public int Height() {
        int deepest = 0;

        foreach (BlockSlot slot in Slots) {
            foreach (BlockNode child in slot.Items) {
                int height = child.Height();
                if (height > deepest) deepest = height;
            }
        }

        return IsControl ? deepest + 1 : 0;
    }

    protected static void CloneInto(BlockSlot from, BlockSlot to) {
        foreach (BlockNode child in from.Items) to.Append(child.Clone());
    }

    public static BlockNode DeepClone(BlockNode node) {
        BlockNode copy = node.Clone();
        CopyCollapse(node, copy);
        return copy;
    }

    private static void CopyCollapse(BlockNode from, BlockNode to) {
        to.IsCollapsed = from.IsCollapsed;

        IReadOnlyList<BlockSlot> source = from.Slots;
        IReadOnlyList<BlockSlot> target = to.Slots;

        for (int i = 0; i < source.Count && i < target.Count; i++) CopyItems(source[i], target[i]);

        if (from is FunctionBlock fromFunction && to is FunctionBlock toFunction)
            CopyItems(fromFunction.Arguments, toFunction.Arguments);
        if (from is CallBlock fromCall && to is CallBlock toCall)
            CopyItems(fromCall.Arguments, toCall.Arguments);
    }

    private static void CopyItems(BlockSlot from, BlockSlot to) {
        for (int i = 0; i < from.Items.Count && i < to.Items.Count; i++) {
            CopyCollapse(from.Items[i], to.Items[i]);
        }
    }
}
