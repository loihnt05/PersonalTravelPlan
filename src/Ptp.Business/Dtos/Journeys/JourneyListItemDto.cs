using System;

namespace Ptp.Business.Dtos.Journeys {
    public sealed class JourneyListItemDto {
        #region Properties

        public long Id {
            get;
            set;
        }

        public string RowVersion {
            get;
            set;
        } = string.Empty;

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

        public DateTime CreatedAt {
            get;
            set;
        }

        public DateTime UpdatedAt {
            get;
            set;
        }

        public long? ThumbnailImageId {
            get;
            set;
        }

        public string? ThumbnailUrl {
            get;
            set;
        }

        #endregion Properties
    }
}
