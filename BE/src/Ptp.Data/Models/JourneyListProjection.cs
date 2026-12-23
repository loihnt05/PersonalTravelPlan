using System;
using Ptp.Common.Enums;

namespace Ptp.Data.Models {
    public sealed class JourneyListProjection {
        #region Properties

        public long Id {
            get;
            set;
        }

        public byte[] RowVersion {
            get;
            set;
        } = Array.Empty<byte>();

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

        public string CountryNameEn {
            get;
            set;
        } = string.Empty;

        public string CountryNameFr {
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

        public JourneyStatus Status {
            get;
            set;
        }

        #endregion Properties
    }
}
