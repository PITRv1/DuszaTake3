using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using DuszaTake3.Blocks;

namespace DuszaTake3
{
    public class ExprDepthBrushConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) {
            int level = value is int depth ? Math.Clamp(depth, 0, BlockRules.MaxExpressionDepth - 1) : 0;
            string key = "ExprDepth" + level + "Brush";

            if (Application.Current != null && Application.Current.TryGetResource(key, null, out object? brush)) return brush;

            return Brushes.Transparent;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
