using System;
using Ptp.Business.Dtos.Common;

namespace Ptp.Business.Dtos.Journeys {
    public class JourneyListItemDto : BaseDto {
        #region Properties

        public string Name {
            get;
            set;
        } = string.Empty;

        public string Description {
            get;
            set;
        } = string.Empty;

        public long CountryId {
            get;
            set;
        }

        public string CountryName {
            get;
            set;
        } = string.Empty;

        public string CountryFlagCode {
            get;
            set;
        } = string.Empty;

        public DateOnly StartDate {
            get;
            set;
        }

        public DateOnly? EndDate {
            get;
            set;
        }

        public long? CurrencyId {
            get;
            set;
        }

        public string? CurrencyCode {
            get;
            set;
        }

        public decimal? Amount {
            get;
            set;
        }

        public string Status {
            get;
            set;
        } = string.Empty;

        public string StatusLabel {
            get;
            set;
        } = string.Empty;

        #endregion Properties
    }
}
