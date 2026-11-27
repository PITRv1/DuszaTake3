using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using DuszaTake3.Blocks;

namespace DuszaTake3.Views;

public partial class SlotView : UserControl
{
    public SlotView() {
        InitializeComponent();
        DataContextChanged += (_, _) => ApplyPanel();
        ApplyPanel();
    }

    public BlockSlot? Slot => DataContext as BlockSlot;

    private void ApplyPanel() {
        BlockList.ItemsPanel = new FuncTemplate<Panel>(() => Slot?.Horizontal == true
            ? new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 }
            : new StackPanel());
    }

    public int IndexAt(Point rootPoint, Visual root) {
        Panel? panel = BlockList.ItemsPanelRoot;
        if (panel == null) return 0;

        bool horizontal = Slot?.Horizontal == true;
        int index = 0;

        foreach (Control child in panel.Children) {
            Point? center = horizontal
                ? child.TranslatePoint(new Point(child.Bounds.Width / 2, 0), root)
                : child.TranslatePoint(new Point(0, child.Bounds.Height / 2), root);
            if (center == null) break;
            if (horizontal ? rootPoint.X > center.Value.X : rootPoint.Y > center.Value.Y) index++;
            else break;
        }

        return index;
    }
}