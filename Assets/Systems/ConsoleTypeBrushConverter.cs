using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using DuszaTake3.ViewModels;

namespace DuszaTake3
{
    public class ConsoleTypeBrushConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) {
            if (value is not ConsoleLogType type || type == ConsoleLogType.Info) return AvaloniaProperty.UnsetValue;

            string key = type switch {
                ConsoleLogType.Config => "ConsoleConfigBrush",
                ConsoleLogType.Run => "ConsoleRunBrush",
                ConsoleLogType.Error => "ConsoleErrorBrush",
                ConsoleLogType.Print => "ConsolePrintBrush",
                _ => "ConsoleConfigBrush"
            };

            if (Application.Current != null && Application.Current.TryGetResource(key, null, out object? brush)) return brush;

            return AvaloniaProperty.UnsetValue;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
