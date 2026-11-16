using Avalonia.Media;

namespace DuszaTake3;

public static class UIHelper
{
    public static SolidColorBrush CreateColorBrush(string hex) => new(Color.Parse(hex));

    public static SolidColorBrush CreateColorBrush(Color color) => new(color);
    /*🥀*/
}