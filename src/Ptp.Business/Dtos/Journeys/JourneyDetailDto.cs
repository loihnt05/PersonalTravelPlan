using System;
using System.Collections.Generic;
using Ptp.Business.Dtos.Reference;

namespace Ptp.Business.Dtos.Journeys {
    public sealed class JourneyDetailDto : JourneyListItemDto {
        #region Properties

        public IReadOnlyList<long> PlaceIds {
            get;
            set;
        } = Array.Empty<long>();

        public IReadOnlyList<PlaceDto> Places {
            get;
            set;
        } = Array.Empty<PlaceDto>();

        public int? DurationDay {
            get;
            set;
        }

        public int? DurationNight {
            get;
            set;
        }

        #endregion Properties
    }
}
