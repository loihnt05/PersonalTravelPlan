using System;
using System.Globalization;
using AutoMapper;
using Ptp.Common.Enums;
using Ptp.Common.Interfaces;

namespace Ptp.Business.Mapping {
    public static class MappingContextHelper {
        #region Fields

        public const string IS_FRENCH_KEY = "IsFrench";
        public const string CULTURE_KEY = "Culture";
        public const string LOCALIZER_KEY = "Localizer";

        #endregion Fields

        #region Methods

        public static bool IsFrench(ResolutionContext context) {
            bool hasValue = context.Items.TryGetValue(IS_FRENCH_KEY, out object? rawValue);
            return hasValue && rawValue is bool isFrench && isFrench;
        }

        public static string GetStatusLabel(ResolutionContext context, JourneyStatus status) {
            bool hasLocalizer = context.Items.TryGetValue(LOCALIZER_KEY, out object? rawLocalizer);
            bool hasCulture = context.Items.TryGetValue(CULTURE_KEY, out object? rawCulture);

            if (hasLocalizer && rawLocalizer is IMessageLocalizer localizer) {
                CultureInfo culture = hasCulture && rawCulture is CultureInfo resolvedCulture
                    ? resolvedCulture
                    : CultureInfo.InvariantCulture;
                return localizer.GetStatusLabel(status, culture);
            }

            return status.ToString();
        }

        public static TDestination MapWithCulture<TDestination>(
            this IMapper mapper,
            object source,
            bool isFrench) {
            return mapper.Map<TDestination>(source, options => {
                options.Items[IS_FRENCH_KEY] = isFrench;
            });
        }

        public static TDestination MapWithLocalization<TDestination>(
            this IMapper mapper,
            object source,
            CultureInfo culture,
            IMessageLocalizer localizer) {
            bool isFrench = localizer.IsFrench(culture);
            return mapper.Map<TDestination>(source, options => {
                options.Items[IS_FRENCH_KEY] = isFrench;
                options.Items[CULTURE_KEY] = culture;
                options.Items[LOCALIZER_KEY] = localizer;
            });
        }

        #endregion Methods
    }
}
