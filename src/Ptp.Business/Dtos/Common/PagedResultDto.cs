using System;
using System.Collections.Generic;

namespace Ptp.Business.Dtos.Common {
    public sealed class PagedResultDto<T> {
        #region Properties

        public IReadOnlyList<T> Items {
            get;
            set;
        } = Array.Empty<T>();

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
