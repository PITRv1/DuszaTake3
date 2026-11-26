using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DuszaTake3.Views;

public class TrendChart : Control
{
    public static readonly StyledProperty<IEnumerable?> ValuesProperty =
        AvaloniaProperty.Register<TrendChart, IEnumerable?>(nameof(Values));

    public static readonly StyledProperty<IEnumerable?> SecondaryValuesProperty =
        AvaloniaProperty.Register<TrendChart, IEnumerable?>(nameof(SecondaryValues));

    public static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<TrendChart, IBrush?>(nameof(Fill));

    public static readonly StyledProperty<IBrush?> StrokeProperty =
        AvaloniaProperty.Register<TrendChart, IBrush?>(nameof(Stroke));

    public static readonly StyledProperty<IBrush?> SecondaryStrokeProperty =
        AvaloniaProperty.Register<TrendChart, IBrush?>(nameof(SecondaryStroke));

    public static readonly StyledProperty<IBrush?> GridLineBrushProperty =
        AvaloniaProperty.Register<TrendChart, IBrush?>(nameof(GridLineBrush));

    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<TrendChart, double>(nameof(Minimum));

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<TrendChart, double>(nameof(Maximum), 100d);

    static TrendChart()
    {
        AffectsRender<TrendChart>(
            ValuesProperty,
            SecondaryValuesProperty,
            FillProperty,
            StrokeProperty,
            SecondaryStrokeProperty,
            GridLineBrushProperty,
            MinimumProperty,
            MaximumProperty);
    }

    public IEnumerable? Values
    {
        get => GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public IEnumerable? SecondaryValues
    {
        get => GetValue(SecondaryValuesProperty);
        set => SetValue(SecondaryValuesProperty, value);
    }

    public IBrush? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public IBrush? Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public IBrush? SecondaryStroke
    {
        get => GetValue(SecondaryStrokeProperty);
        set => SetValue(SecondaryStrokeProperty, value);
    }

    public IBrush? GridLineBrush
    {
        get => GetValue(GridLineBrushProperty);
        set => SetValue(GridLineBrushProperty, value);
    }

    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ValuesProperty)
            Watch(change.OldValue, change.NewValue);
        else if (change.Property == SecondaryValuesProperty)
            Watch(change.OldValue, change.NewValue);
    }

    private void Watch(object? oldValue, object? newValue)
    {
        if (oldValue is INotifyCollectionChanged oldCollection)
            oldCollection.CollectionChanged -= SeriesChanged;

        if (newValue is INotifyCollectionChanged newCollection)
            newCollection.CollectionChanged += SeriesChanged;
    }

    private void SeriesChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        if (Fill != null)
            context.DrawRectangle(Fill, null, bounds, 4, 4);

        IBrush gridBrush = GridLineBrush ?? Brushes.LightGray;
        var gridPen = new Pen(gridBrush, 1);

        for (int i = 0; i <= 4; i++)
        {
            double y = bounds.Height * i / 4.0;
            context.DrawLine(gridPen, new Point(0, y), new Point(bounds.Width, y));
        }

        DrawSeries(context, Values, Stroke ?? Brushes.DodgerBlue, bounds);
        DrawSeries(context, SecondaryValues, SecondaryStroke ?? Brushes.Orange, bounds);
    }

    private void DrawSeries(DrawingContext context, IEnumerable? series, IBrush brush, Rect bounds)
    {
        if (series == null) return;

        var points = new List<double>();
        foreach (object? item in series)
        {
            if (item != null) points.Add(Convert.ToDouble(item));
        }

        if (points.Count == 0) return;

        double maximum = Maximum > Minimum ? Maximum : Minimum + 1;
        double span = maximum - Minimum;

        var geometry = new StreamGeometry();

        using (StreamGeometryContext figure = geometry.Open())
        {
            for (int i = 0; i < points.Count; i++)
            {
                double x = points.Count == 1 ? 0 : bounds.Width * i / (points.Count - 1);
                double value = Math.Clamp(points[i], Minimum, maximum);
                double y = bounds.Height - (value - Minimum) / span * bounds.Height;
                var point = new Point(x, y);

                if (i == 0) figure.BeginFigure(point, false);
                else figure.LineTo(point);
            }

            figure.EndFigure(false);
        }

        context.DrawGeometry(null, new Pen(brush, 1.5), geometry);
    }
}
