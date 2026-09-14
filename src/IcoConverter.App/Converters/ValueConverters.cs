using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using IcoConverter.App.Models;

namespace IcoConverter.App.Converters;

public class StatusToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush s_pendingBrush = new((Color)ColorConverter.ConvertFromString("#94A3B8"));
    private static readonly SolidColorBrush s_processingBrush = new((Color)ColorConverter.ConvertFromString("#F59E0B"));
    private static readonly SolidColorBrush s_successBrush = new((Color)ColorConverter.ConvertFromString("#10B981"));
    private static readonly SolidColorBrush s_failedBrush = new((Color)ColorConverter.ConvertFromString("#EF4444"));

    static StatusToBrushConverter()
    {
        s_pendingBrush.Freeze();
        s_processingBrush.Freeze();
        s_successBrush.Freeze();
        s_failedBrush.Freeze();
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is ConversionStatus status)
        {
            return status switch
            {
                ConversionStatus.Pending => s_pendingBrush,
                ConversionStatus.Processing => s_processingBrush,
                ConversionStatus.Success => s_successBrush,
                ConversionStatus.Failed => s_failedBrush,
                _ => s_pendingBrush
            };
        }
        return s_pendingBrush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class StatusToBadgeBackgroundConverter : IValueConverter
{
    private static readonly SolidColorBrush s_pendingBg = new((Color)ColorConverter.ConvertFromString("#1E293B"));
    private static readonly SolidColorBrush s_processingBg = new((Color)ColorConverter.ConvertFromString("#3E280C"));
    private static readonly SolidColorBrush s_successBg = new((Color)ColorConverter.ConvertFromString("#063826"));
    private static readonly SolidColorBrush s_failedBg = new((Color)ColorConverter.ConvertFromString("#3B0F15"));

    static StatusToBadgeBackgroundConverter()
    {
        s_pendingBg.Freeze();
        s_processingBg.Freeze();
        s_successBg.Freeze();
        s_failedBg.Freeze();
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is ConversionStatus status)
        {
            return status switch
            {
                ConversionStatus.Pending => s_pendingBg,
                ConversionStatus.Processing => s_processingBg,
                ConversionStatus.Success => s_successBg,
                ConversionStatus.Failed => s_failedBg,
                _ => s_pendingBg
            };
        }
        return s_pendingBg;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class StatusToTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is ConversionStatus status)
        {
            return status switch
            {
                ConversionStatus.Pending => "Ready",
                ConversionStatus.Processing => "Converting...",
                ConversionStatus.Success => "Converted",
                ConversionStatus.Failed => "Failed",
                _ => "Unknown"
            };
        }
        return string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class BooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool boolVal = value is bool b && b;
        bool invert = parameter is string s && s.Equals("Invert", StringComparison.OrdinalIgnoreCase);

        if (invert) boolVal = !boolVal;

        return boolVal ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        int count = value is int c ? c : 0;
        bool invert = parameter is string s && s.Equals("Invert", StringComparison.OrdinalIgnoreCase);

        bool hasItems = count > 0;
        if (invert) hasItems = !hasItems;

        return hasItems ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool notNull = value != null;
        if (value is string s) notNull = !string.IsNullOrWhiteSpace(s);

        bool invert = parameter is string p && p.Equals("Invert", StringComparison.OrdinalIgnoreCase);
        if (invert) notNull = !notNull;

        return notNull ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
