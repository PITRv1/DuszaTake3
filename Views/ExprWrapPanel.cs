using System.Linq;
using Avalonia;
using Avalonia.Controls;

namespace DuszaTake3.Views;

public class ExprWrapPanel : WrapPanel
{
    protected override Size ArrangeOverride(Size finalSize) {
        Size size = base.ArrangeOverride(finalSize);

        int lines = 1;
        double used = 0;

        foreach (Control child in Children.Where(child => child.IsVisible)) {
            if (used > 0 && used + child.Bounds.Width > size.Width + 0.5) {
                lines++;
                used = 0;
            }

            used += child.Bounds.Width;
        }

        Classes.Set("wrapped", lines > 1);

        return size;
    }
}
