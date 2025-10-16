using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace zbeubarium_app.Converters
{
    /// <summary>
    /// Convertit un pourcentage (0-100) en valeur de progression (0-1) pour ProgressBar
    /// </summary>
    public class PercentageToProgressConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double percentage)
            {
                // Convertir 0-100 en 0-1
                return percentage / 100.0;
            }
            return 0.0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
