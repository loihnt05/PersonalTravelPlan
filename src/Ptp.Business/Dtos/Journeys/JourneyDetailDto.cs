using System;
using System.Collections.Generic;
using Ptp.Business.Dtos.Images;
using Ptp.Business.Dtos.Reference;

namespace Ptp.Business.Dtos.Journeys {
    public sealed class JourneyDetailDto {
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

        public IReadOnlyList<long> PlaceIds {
            get;
            set;
        } = Array.Empty<long>();

        public IReadOnlyList<PlaceDto> Places {
            get;
            set;
        } = Array.Empty<PlaceDto>();

        public IReadOnlyList<JourneyImageDto> Images {
            get;
            set;
        } = Array.Empty<JourneyImageDto>();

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

        public int? DurationDay {
            get;
            set;
        }

        public int? DurationNight {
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

        #endregion Properties
    }
}
