using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using DuszaTake3.Blocks;

namespace DuszaTake3.Views;

public class FoldPanel : ContentControl
{
    public static readonly StyledProperty<bool> IsCollapsedProperty =
        AvaloniaProperty.Register<FoldPanel, bool>(nameof(IsCollapsed), defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public static readonly DirectProperty<FoldPanel, bool> ShowToggleProperty =
        AvaloniaProperty.RegisterDirect<FoldPanel, bool>(nameof(ShowToggle), panel => panel.ShowToggle);

    private bool _showToggle;

    public bool IsCollapsed {
        get => GetValue(IsCollapsedProperty);
        set => SetValue(IsCollapsedProperty, value);
    }

    public bool ShowToggle {
        get => _showToggle;
        private set => SetAndRaise(ShowToggleProperty, ref _showToggle, value);
    }

    protected override Size ArrangeOverride(Size finalSize) {
        Size size = base.ArrangeOverride(finalSize);
        UpdateFold();
        return size;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) {
        base.OnPropertyChanged(change);

        if (change.Property == IsCollapsedProperty) UpdateFold();
    }

    private void UpdateFold() {
        bool wraps = this.GetVisualDescendants().OfType<ExprWrapPanel>().Any(panel => panel.Classes.Contains("wrapped"));
        bool hasStatements = DataContext is BlockNode node && node.Slots.Any(slot => slot.Items.Count > 0);
        bool longerThanOneLine = wraps || hasStatements;

        if (Content is Control content) content.Classes.Set("multiline", !IsCollapsed && longerThanOneLine);

        ShowToggle = longerThanOneLine || IsCollapsed;
    }
}
