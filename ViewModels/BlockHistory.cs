using System;
using System.Collections.Generic;
using System.Linq;
using DuszaTake3.Blocks;

namespace DuszaTake3.ViewModels;

public sealed class BlockHistory
{
    public const int MaxUndoSteps = 64;

    public sealed class Entry
    {
        public BlockSlot Root { get; }
        public string? SelectionPath { get; set; }

        public Entry(BlockSlot root, string? selectionPath) {
            Root = root;
            SelectionPath = selectionPath;
        }
    }

    private readonly List<Entry> _undo = new();
    private readonly List<Entry> _redo = new();
    private Entry _baseline;

    public BlockHistory(BlockSlot program, string? selectionPath) {
        _baseline = new Entry(Snapshot(program), selectionPath);
    }

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public bool Record(BlockSlot program, string? selectionPath) {
        if (BlockCodec.ToText(program).SequenceEqual(BlockCodec.ToText(_baseline.Root))) {
            _baseline.SelectionPath = selectionPath;
            return false;
        }

        _undo.Add(_baseline);

        while (_undo.Count > MaxUndoSteps) _undo.RemoveAt(0);

        _redo.Clear();
        _baseline = new Entry(Snapshot(program), selectionPath);
        return true;
    }

    public void SyncSelection(BlockSlot program, string? selectionPath) {
        if (BlockCodec.ToText(program).SequenceEqual(BlockCodec.ToText(_baseline.Root)))
            _baseline.SelectionPath = selectionPath;
    }

    public Entry? Undo(BlockSlot current, string? selectionPath) {
        if (_undo.Count == 0) return null;

        Entry entry = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add(new Entry(current, selectionPath));
        _baseline = new Entry(Snapshot(entry.Root), entry.SelectionPath);

        return new Entry(entry.Root, entry.SelectionPath);
    }

    public Entry? Redo(BlockSlot current, string? selectionPath) {
        if (_redo.Count == 0) return null;

        Entry entry = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add(new Entry(current, selectionPath));
        _baseline = new Entry(Snapshot(entry.Root), entry.SelectionPath);

        return new Entry(entry.Root, entry.SelectionPath);
    }

    public void Reset(BlockSlot program, string? selectionPath) {
        _undo.Clear();
        _redo.Clear();
        _baseline = new Entry(Snapshot(program), selectionPath);
    }

    public static string? PathOf(BlockNode? node) {
        var parts = new List<string>();

        while (node != null) {
            BlockSlot? slot = node.ParentSlot;
            if (slot == null) return null;

            int index = slot.Items.IndexOf(node);
            if (index < 0) return null;

            parts.Insert(0, SlotKey(slot) + ":" + index);
            node = slot.Owner;
        }

        return parts.Count == 0 ? null : string.Join("/", parts);
    }

    public static BlockNode? Find(BlockSlot program, string? path) {
        if (string.IsNullOrEmpty(path)) return null;

        string[] parts = path.Split('/');
        BlockNode? node = ItemAt(program, parts[0]);

        for (int i = 1; node != null && i < parts.Length; i++) {
            BlockSlot? slot = SlotAt(node, parts[i]);
            node = slot == null ? null : ItemAt(slot, parts[i]);
        }

        return node;
    }

    private static string SlotKey(BlockSlot slot) {
        BlockNode? owner = slot.Owner;
        if (owner == null) return "";

        if (owner is FunctionBlock function && ReferenceEquals(function.Arguments, slot)) return "A";
        if (owner is CallBlock call && ReferenceEquals(call.Arguments, slot)) return "A";

        for (int i = 0; i < owner.Slots.Count; i++) {
            if (ReferenceEquals(owner.Slots[i], slot)) return i.ToString();
        }

        return "";
    }

    private static BlockSlot? SlotAt(BlockNode owner, string part) {
        int colon = part.IndexOf(':');
        if (colon < 0) return null;

        string key = part[..colon];

        if (key == "A") {
            if (owner is FunctionBlock function) return function.Arguments;
            if (owner is CallBlock call) return call.Arguments;
            return null;
        }

        if (!int.TryParse(key, out int index) || index < 0 || index >= owner.Slots.Count) return null;
        return owner.Slots[index];
    }

    private static BlockNode? ItemAt(BlockSlot slot, string part) {
        int colon = part.IndexOf(':');
        if (colon < 0) return null;

        if (!int.TryParse(part[(colon + 1)..], out int index)) return null;
        if (index < 0 || index >= slot.Items.Count) return null;

        return slot.Items[index];
    }

    private static BlockSlot Snapshot(BlockSlot slot) {
        var copy = new BlockSlot(slot.Name, null, slot.ArgumentsOnly, slot.Horizontal);

        foreach (BlockNode node in slot.Items) copy.Append(BlockNode.DeepClone(node));
        return copy;
    }
}
