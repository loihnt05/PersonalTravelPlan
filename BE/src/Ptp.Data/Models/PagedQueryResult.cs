using System;
using System.Collections.Generic;

namespace Ptp.Data.Models {
    public sealed class PagedQueryResult<T> {
        #region Constructors

        public PagedQueryResult(
            IReadOnlyList<T> items,
            int totalCount,
            int effectiveTotalCount,
            bool isLimitReached) {
            Items = items ?? Array.Empty<T>();
            TotalCount = totalCount;
            EffectiveTotalCount = effectiveTotalCount;
            IsLimitReached = isLimitReached;
        }

        #endregion Constructors

        #region Properties

        public IReadOnlyList<T> Items {
            get;
        }

        public int TotalCount {
            get;
        }

        public int EffectiveTotalCount {
            get;
        }

        public bool IsLimitReached {
            get;
        }

        #endregion Properties
    }
}
