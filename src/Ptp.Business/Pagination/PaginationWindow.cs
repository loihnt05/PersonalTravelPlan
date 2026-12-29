using System;
using System.Collections.Generic;
using Ptp.Business.Dtos.Common;
using Ptp.Business.Options;

namespace Ptp.Business.Pagination {
    public sealed class PaginationWindow {
        #region Constructors

        private PaginationWindow(
            int page,
            int pageSize,
            int totalCount,
            int effectiveTotalCount,
            int totalPages,
            bool isLimitReached,
            int skipCount,
            int takeCount) {
            Page = page;
            PageSize = pageSize;
            TotalCount = totalCount;
            EffectiveTotalCount = effectiveTotalCount;
            TotalPages = totalPages;
            IsLimitReached = isLimitReached;
            SkipCount = skipCount;
            TakeCount = takeCount;
        }

        #endregion Constructors

        #region Properties

        public int Page {
            get;
        }

        public int PageSize {
            get;
        }

        public int TotalCount {
            get;
        }

        public int EffectiveTotalCount {
            get;
        }

        public int TotalPages {
            get;
        }

        public bool IsLimitReached {
            get;
        }

        public int SkipCount {
            get;
        }

        public int TakeCount {
            get;
        }

        public bool HasItems {
            get {
                return TakeCount > 0;
            }
        }

        #endregion Properties

        #region Methods

        public static PaginationWindow Create(
            int? requestedPage,
            int? requestedPageSize,
            int totalCount,
            SearchOptions options) {
            int page = requestedPage.HasValue && requestedPage.Value > 0
                ? requestedPage.Value
                : 1;
            int rawPageSize = requestedPageSize.HasValue && requestedPageSize.Value > 0
                ? requestedPageSize.Value
                : options.DefaultPageSize;
            int pageSize = Math.Min(rawPageSize, options.MaxPageSize);

            bool isLimitReached = totalCount > options.MaxSearchRows;
            int effectiveTotalCount = isLimitReached ? options.MaxSearchRows : totalCount;
            int totalPages = effectiveTotalCount == 0
                ? 0
                : (int)Math.Ceiling(effectiveTotalCount / (double)pageSize);

            long skipCountLong = ((long)page - 1L) * pageSize;
            if (effectiveTotalCount <= 0 || skipCountLong >= effectiveTotalCount) {
                return new PaginationWindow(
                    page,
                    pageSize,
                    totalCount,
                    effectiveTotalCount,
                    totalPages,
                    isLimitReached,
                    0,
                    0);
            }

            int skipCount = (int)skipCountLong;
            int remainingRows = effectiveTotalCount - skipCount;
            int takeCount = Math.Min(pageSize, remainingRows);

            return new PaginationWindow(
                page,
                pageSize,
                totalCount,
                effectiveTotalCount,
                totalPages,
                isLimitReached,
                skipCount,
                takeCount);
        }

        public PagedResultDto<T> ToPagedResult<T>(IReadOnlyList<T> items) {
            return new PagedResultDto<T> {
                Items = items,
                Page = Page,
                PageSize = PageSize,
                TotalCount = TotalCount,
                EffectiveTotalCount = EffectiveTotalCount,
                TotalPages = TotalPages,
                IsLimitReached = IsLimitReached
            };
        }

        public PagedResultDto<T> ToEmptyResult<T>() {
            return ToPagedResult<T>(Array.Empty<T>());
        }

        #endregion Methods
    }
}
