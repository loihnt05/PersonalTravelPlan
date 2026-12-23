using System.Globalization;
using Ptp.Common.Enums;

namespace Ptp.Common.Interfaces {
    public interface IMessageLocalizer {
        #region Methods

        string GetText(string key, params object[] arguments);

        string GetText(string key, CultureInfo culture, params object[] arguments);

        string GetStatusLabel(JourneyStatus status, CultureInfo culture);

        bool IsFrench(CultureInfo culture);

        #endregion Methods
    }
}
