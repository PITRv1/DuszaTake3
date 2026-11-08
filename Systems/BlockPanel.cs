using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DuszaTake3;

public class BlockPanel : StackPanel
{
    public static readonly StyledProperty<IBrush?> BorderBrushProperty =
        AvaloniaProperty.Register<BlockPanel, IBrush?>(nameof(BorderBrush));
    public static readonly StyledProperty<double> BorderThicknessProperty =
        AvaloniaProperty.Register<BlockPanel, double>(nameof(BorderThickness));
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        AvaloniaProperty.Register<BlockPanel, CornerRadius>(nameof(CornerRadius));

    public IBrush? BorderBrush { get => GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }
    public double BorderThickness { get => GetValue(BorderThicknessProperty); set => SetValue(BorderThicknessProperty, value); }
    public CornerRadius CornerRadius { get => GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }

    static BlockPanel()
    {
        AffectsRender<BlockPanel>(BorderBrushProperty, BorderThicknessProperty, CornerRadiusProperty);
    }

    // Makes existing "StackPanel.CodeBlock" style selectors still match
    protected override Type StyleKeyOverride => typeof(StackPanel);

    // public override void Render(DrawingContext context)
    // {
    //     base.Render(context); // draws Background
    //     if (BorderBrush is null || BorderThickness <= 0) return;

    //     var half = BorderThickness / 2;
    //     var rect = new Rect(Bounds.Size).Deflate(half);
    //     context.DrawRectangle(null, new Pen(BorderBrush, BorderThickness),
    //                           new RoundedRect(rect, CornerRadius));
    // }
}