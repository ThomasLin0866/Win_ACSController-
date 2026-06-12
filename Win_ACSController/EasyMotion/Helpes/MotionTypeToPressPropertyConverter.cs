using System;
using System.Globalization;
using System.Windows.Data;
using Win_ACSController_472.Model;

namespace EasyMotion.Helpes
{
    internal class MotionTypeToPressPropertyConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2 || values[0] == null || values[1] == null || parameter == null)
                return false;

            MotionTypeEnum motionType;
            if (values[0] is MotionTypeEnum enumValue)
            {
                motionType = enumValue;
            }
            else if (values[0] is string stringValue && Enum.TryParse(stringValue, out MotionTypeEnum parsedValue))
            {
                motionType = parsedValue;
            }
            else if (values[0] is int intValue)
            {
                motionType = (MotionTypeEnum)intValue;
            }
            else
            {
                return false;
            }

            var vm = values[1];
            var baseProp = parameter as string; // 例如 "IsFarPress"

            var propName = baseProp + (motionType == MotionTypeEnum.Jog ? "_Jog" : "_Step");
            var prop = vm.GetType().GetProperty(propName);
            return prop?.GetValue(vm);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
