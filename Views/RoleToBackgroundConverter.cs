using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using BielikWpfChatDemo.Models;

namespace BielikWpfChatDemo.Views;

public sealed class RoleToBackgroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is ChatRole role)
        {
            return role switch
            {
                ChatRole.User => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#631E36")),
                ChatRole.Assistant => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#000F82")),
                ChatRole.System => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2A4263")),
                _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2A4263"))
            };
        }

        return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2A4263"));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

