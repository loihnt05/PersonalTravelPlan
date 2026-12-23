using System;
using System.Globalization;
using System.Resources;
using Ptp.Common.Constants;
using Ptp.Common.Enums;
using Ptp.Common.Interfaces;

namespace Ptp.Common.Localization {
    public sealed class ResourceMessageLocalizer : IMessageLocalizer {
        #region Fields

        private static readonly ResourceManager s_resourceManager =
            new ResourceManager("Ptp.Common.Resources.Messages", typeof(ResourceMessageLocalizer).Assembly);

        #endregion Fields

        #region Methods

        public string GetText(string key, params object[] arguments) {
            return GetText(key, CultureInfo.CurrentUICulture, arguments);
        }

        public string GetText(string key, CultureInfo culture, params object[] arguments) {
            CultureInfo effectiveCulture = culture ?? CultureInfo.CurrentUICulture;
            string? template = s_resourceManager.GetString(key, effectiveCulture);
            if (template == null) {
                return key;
            }

            bool hasArguments = arguments != null && arguments.Length > 0;
            if (hasArguments) {
                return string.Format(effectiveCulture, template, arguments!);
            }

            return template;
        }

        public string GetStatusLabel(JourneyStatus status, CultureInfo culture) {
            switch (status) {
                case JourneyStatus.Planning:
                    return GetText(LocalizationKeys.STATUS_PLANNING, culture);
                case JourneyStatus.InProgress:
                    return GetText(LocalizationKeys.STATUS_IN_PROGRESS, culture);
                case JourneyStatus.Finished:
                    return GetText(LocalizationKeys.STATUS_FINISHED, culture);
                default:
                    throw new ArgumentOutOfRangeException(nameof(status), status, "Unsupported journey status.");
            }
        }

        public bool IsFrench(CultureInfo culture) {
            if (culture == null) {
                return false;
            }

            return ValidationConstants.FRENCH_LANGUAGE.Equals(
                culture.TwoLetterISOLanguageName,
                StringComparison.OrdinalIgnoreCase);
        }

        #endregion Methods
    }
}
