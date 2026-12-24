using System;
using Ptp.Common.Enums;

namespace Ptp.Data.Models {
    public sealed class JourneySearchFilter {
        #region Properties

        public string? Keyword {
            get;
            set;
        }

        public JourneyStatus? Status {
            get;
            set;
        }

        public long? CountryId {
            get;
            set;
        }

        public long? CurrencyId {
            get;
            set;
        }

        public decimal? AmountFrom {
            get;
            set;
        }

        public decimal? AmountTo {
            get;
            set;
        }

        public DateOnly? StartDateFrom {
            get;
            set;
        }

        public DateOnly? StartDateTo {
            get;
            set;
        }

        public DateOnly? EndDateFrom {
            get;
            set;
        }

        public DateOnly? EndDateTo {
            get;
            set;
        }

        public string SortBy {
            get;
            set;
        } = "startDate";

        public bool IsDescending {
            get;
            set;
        }

        public bool UseFrenchNames {
            get;
            set;
        }

        public int Page {
            get;
            set;
        } = 1;

        public int PageSize {
            get;
            set;
        } = 5;

        public int MaxRowsLimit {
            get;
            set;
        } = 300;

        #endregion Properties
    }
}
