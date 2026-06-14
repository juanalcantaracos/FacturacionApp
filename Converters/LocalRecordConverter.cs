using System.Globalization;

namespace FacturacionApp.Converters
{
    public class LocalRecordConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (parameter?.ToString() == "icon")
            {
                if (value is bool isExpanded)
                {
                    return isExpanded ? "−" : "+";
                }
                return "+";
            }

            if (value is int id)
            {
                // Si el ID es 0, es un registro local pendiente
                return id == 0;
            }
            return false;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
