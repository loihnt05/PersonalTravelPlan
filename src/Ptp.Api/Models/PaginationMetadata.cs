namespace Ptp.Api.Models {
    public sealed class PaginationMetadata {
        #region Properties

        public int Page {
            get;
            set;
        }

        public int PageSize {
            get;
            set;
        }

        public int TotalCount {
            get;
            set;
        }

        public int EffectiveTotalCount {
            get;
            set;
        }

        public int TotalPages {
            get;
            set;
        }

        public bool IsLimitReached {
            get;
            set;
        }

        #endregion Properties
    }
}
