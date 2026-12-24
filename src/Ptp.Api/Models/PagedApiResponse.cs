using System;
using System.Collections.Generic;
using Ptp.Business.Dtos.Common;

namespace Ptp.Api.Models {
    public sealed class PagedApiResponse<T> : ApiResponse<IReadOnlyList<T>> {
        #region Properties

        public PaginationMetadata Pagination {
            get;
            set;
        } = new PaginationMetadata();

        #endregion Properties

        #region Methods

        public static PagedApiResponse<T> FromPagedResult(
            int status,
            string message,
            PagedResultDto<T> pagedResult) {
            return new PagedApiResponse<T> {
                Status = status,
                Success = true,
                Message = message,
                Data = pagedResult.Items ?? Array.Empty<T>(),
                Pagination = new PaginationMetadata {
                    Page = pagedResult.Page,
                    PageSize = pagedResult.PageSize,
                    TotalCount = pagedResult.TotalCount,
                    EffectiveTotalCount = pagedResult.EffectiveTotalCount,
                    TotalPages = pagedResult.TotalPages,
                    IsLimitReached = pagedResult.IsLimitReached
                },
                ErrorCode = null,
                FieldErrors = null,
                TraceId = null
            };
        }

        #endregion Methods
    }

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
