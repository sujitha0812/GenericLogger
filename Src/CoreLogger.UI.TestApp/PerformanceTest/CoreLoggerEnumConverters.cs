using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace CoreLogger.UI.TestApp
{
    /// <summary>Binds a RadioButton's IsChecked to an enum-typed property.
    /// ConverterParameter is the enum value name as a string, e.g. "Standard".</summary>
    public class EnumToBooleanConverter : IValueConverter
    {
        public object Convert(object value,Type targetType,object parameter,CultureInfo culture)
        {
            if (value == null || parameter == null)
                return false;

            return value.Equals(
                Enum.Parse(value.GetType(), parameter.ToString()));
        }

        public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)
        {
            if (value is bool isChecked &&
                isChecked &&
                parameter != null)
            {
                return Enum.Parse(
                    targetType,
                    parameter.ToString());
            }

            return Binding.DoNothing;
        }
    }

    /// <summary>Shows/collapses an element based on whether a bound enum
    /// property equals ConverterParameter (enum value name as a string).</summary>
    public class EnumToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value != null && parameter != null && value.ToString() == parameter.ToString()
                ? Visibility.Visible
                : Visibility.Collapsed;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
