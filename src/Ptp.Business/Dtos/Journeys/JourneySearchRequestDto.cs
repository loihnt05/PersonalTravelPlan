using System;
using Ptp.Common.Enums;

namespace Ptp.Business.Dtos.Journeys {
    public sealed class JourneySearchRequestDto {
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

        public string? SortBy {
            get;
            set;
        }

        public string? SortDirection {
            get;
            set;
        }

        public int? Page {
            get;
            set;
        }

        public int? PageSize {
            get;
            set;
        }

        #endregion Properties
    }
}
