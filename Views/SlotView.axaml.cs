using Avalonia;
using Avalonia.Controls;
using DuszaTake3.Blocks;

namespace DuszaTake3.Views;

public partial class SlotView : UserControl
{
    public SlotView() {
        InitializeComponent();
    }

    public BlockSlot? Slot => DataContext as BlockSlot;

    public int IndexAt(Point rootPoint, Visual root) {
        Panel? panel = BlockList.ItemsPanelRoot;
        if (panel == null) return 0;

        int index = 0;

        foreach (Control child in panel.Children) {
            Point? center = child.TranslatePoint(new Point(0, child.Bounds.Height / 2), root);
            if (center == null) break;
            if (rootPoint.Y > center.Value.Y) index++;
            else break;
        }

        return index;
    }
}