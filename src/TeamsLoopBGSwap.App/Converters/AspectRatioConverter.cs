using System.Globalization;
using System.Windows.Data;

namespace TeamsLoopBGSwap.App.Converters;

public sealed class AspectRatioConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var ratio = parameter is string text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0.5625;
        return value is double width && width > 0 ? Math.Round(width * ratio) : 0d;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
