using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;
using DuszaTake3.Blocks;
using DuszaTake3.Views;

namespace DuszaTake3;

public class BlockDragController
{
    private const double Threshold = 6;

    private readonly Control _root;
    private readonly Border _ghost;
    private readonly ContentControl _ghostContent;
    private Point _grab;

    private BlockNode? _node;
    private bool _isFresh;
    private bool _dragging;
    private Point _start;
    private BlockSlot? _hoverSlot;
    private ValueExpr? _hoverExpr;
    private int _hoverIndex;
    private BlockNode? _markedNode;
    private BlockSlot? _markedSlot;
    private ValueExpr? _markedExpr;
    private readonly Border _trash;
    private bool _overTrash;

    public event Action? Dropped;

    public BlockDragController(Control root, Canvas overlay, Border trash) {
        _trash = trash;

        _root = root;
        _ghostContent = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        _ghost = new Border { IsVisible = false, IsHitTestVisible = false, Child = _ghostContent };
        _ghost.Classes.Add("dragGhost");
        overlay.Children.Add(_ghost);

        _root.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel);
        _root.AddHandler(InputElement.PointerMovedEvent, OnMoved, RoutingStrategies.Tunnel);
        _root.AddHandler(InputElement.PointerReleasedEvent, OnReleased, RoutingStrategies.Tunnel);
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e) {
        if (!e.GetCurrentPoint(_root).Properties.IsLeftButtonPressed) return;
        if (e.Source is not Visual source) return;

        foreach (Visual visual in source.GetSelfAndVisualAncestors()) {
            if (visual is TextBox || visual is ComboBox || visual is Button) return;

            if (visual is Border border && border.DataContext is BlockNode node) {
                if (border.Classes.Contains("paletteItem")) Begin(node, true, e, border);
                else if (border.Classes.Contains("block")) Begin(node, false, e, border);
                else continue;
                return;
            }
        }
    }

    private void Begin(BlockNode node, bool isFresh, PointerPressedEventArgs e, Visual source) {
        _node = node;
        _isFresh = isFresh;
        _dragging = false;
        _start = e.GetPosition(_root);
        _grab = e.GetPosition(source);
        e.Pointer.Capture(_root);
    }

    private void OnMoved(object? sender, PointerEventArgs e) {
        if (_node == null) return;

        Point point = e.GetPosition(_root);

        if (!_dragging) {
            if (Math.Abs(point.X - _start.X) + Math.Abs(point.Y - _start.Y) < Threshold) return;

            _dragging = true;
            _node.IsDragging = !_isFresh;
            BlockNode preview = _node.Clone();
            preview.IsCollapsed = _node.IsCollapsed;
            _ghostContent.Content = preview;
            _ghost.IsVisible = true;
            _trash.IsVisible = true;
        }

        Canvas.SetLeft(_ghost, point.X - _grab.X);
        Canvas.SetTop(_ghost, point.Y - _grab.Y);
        UpdateTarget(point);
    }

    private void UpdateTarget(Point point) {
        ClearMarker();
        _hoverSlot = null;
        _hoverExpr = null;
        _overTrash = false;
        _trash.Classes.Set("hot", false);

        if (_root.InputHitTest(point) is not Visual hit || _node == null) return;

        foreach (Visual visual in hit.GetSelfAndVisualAncestors()) {
            if (visual == _trash) {
                _overTrash = !_isFresh;
                _trash.Classes.Set("hot", _overTrash);
                return;
            }

            if (visual is Border { DataContext: ValueExpr expr } && visual.Classes.Contains("expr")) {
                bool value = _node.Kind == BlockKind.Expression || _node.Kind == BlockKind.Argument ||
                             (_node.Kind == BlockKind.List && IsSetValue(expr, visual));
                bool call = _node.Kind == BlockKind.Call && expr.AcceptsCall;
                if (!value && !call) continue;

                _hoverExpr = expr;
                _markedExpr = expr;
                expr.DropTarget = true;
                return;
            }

            if (visual is SlotView slotView && slotView.Slot != null) {
                BlockSlot slot = slotView.Slot;
                int index = slotView.IndexAt(point, _root);
                if (!BlockRules.CanInsert(slot, _node, BlockOps.InsertIndex(_node, slot, index))) continue;

                _hoverSlot = slot;
                _hoverIndex = index;
                Mark(slot, _hoverIndex);
                return;
            }
        }
    }

    private void Mark(BlockSlot slot, int index) {
        if (index < slot.Items.Count) {
            _markedNode = slot.Items[index];
            _markedNode.DropBefore = true;
        } else {
            _markedSlot = slot;
            slot.DropAtEnd = true;
        }
    }

    private void ClearMarker() {
        if (_markedNode != null) _markedNode.DropBefore = false;
        if (_markedSlot != null) _markedSlot.DropAtEnd = false;
        if (_markedExpr != null) _markedExpr.DropTarget = false;
        _markedNode = null;
        _markedSlot = null;
        _markedExpr = null;
    }

    private static bool IsSetValue(ValueExpr expr, Visual visual) {
        foreach (Visual ancestor in visual.GetSelfAndVisualAncestors()) {
            if (ancestor is Border { DataContext: BlockNode node })
                return node is SetBlock set && ReferenceEquals(set.Value, expr);
        }

        return false;
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e) {
        if (_node == null) return;

        BlockNode node = _node;
        BlockSlot? slot = _hoverSlot;
        ValueExpr? expr = _hoverExpr;
        int index = _hoverIndex;
        bool wasDragging = _dragging;
        bool isFresh = _isFresh;

        ClearMarker();
        node.IsDragging = false;
        _ghost.IsVisible = false;
        _ghostContent.Content = null;
        _trash.IsVisible = false;
        _node = null;
        _dragging = false;
        _hoverSlot = null;
        _hoverExpr = null;
        e.Pointer.Capture(null);

        bool overTrash = _overTrash;
        _overTrash = false;
        _trash.Classes.Set("hot", false);

        if (wasDragging && overTrash) {
            BlockOps.Remove(node);
            Dropped?.Invoke();
            return;
        }

        if (!wasDragging) return;

        if (expr != null && node is ExprBlock exprBlock) {
            expr.CopyFrom(exprBlock.Value);
            Dropped?.Invoke();
            return;
        }

        if (expr != null && node is CallBlock call) {
            CallBlock movedCall = isFresh ? (CallBlock)call.Clone() : call;
            BlockOps.Remove(movedCall);
            expr.SetCall(movedCall);
            Dropped?.Invoke();
            return;
        }

        if (slot == null) return;

        BlockNode moved = isFresh ? node.Clone() : node;
        if (BlockOps.Move(moved, slot, index)) Dropped?.Invoke();
    }
}