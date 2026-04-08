using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace login.Converters
{

    public class BoolToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool activo && activo)
                return new SolidColorBrush(Color.FromRgb(0x0C, 0x7A, 0x2C));
            return new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public class BoolToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => (value is bool activo && activo) ? "✓ Activo" : "✗ Inactivo";

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public class BoolToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool activo && activo)
                return new SolidColorBrush(Color.FromRgb(0x0C, 0x7A, 0x2C));
            return new SolidColorBrush(Color.FromRgb(0xDD, 0xDD, 0xDD));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}