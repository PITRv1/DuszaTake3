using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace DuszaTake3
{
    public class ThirdSizeConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) {
            return value is double size ? size / 3 : AvaloniaProperty.UnsetValue;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
