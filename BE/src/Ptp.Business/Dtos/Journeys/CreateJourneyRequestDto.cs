using System;
using System.Collections.Generic;
using Ptp.Common.Enums;

namespace Ptp.Business.Dtos.Journeys {
    public class CreateJourneyRequestDto {
        #region Properties

        public string? Name {
            get;
            set;
        }

        public string? Description {
            get;
            set;
        }

        public long? CountryId {
            get;
            set;
        }

        public List<long> PlaceIds {
            get;
            set;
        } = new List<long>();

        public DateOnly? StartDate {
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

        public JourneyStatus? Status {
            get;
            set;
        }

        #endregion Properties
    }
}
