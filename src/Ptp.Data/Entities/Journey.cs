using System;
using System.Collections.Generic;
using Ptp.Common.Enums;

namespace Ptp.Data.Entities {
    public sealed class Journey : BaseEntity {
        #region Properties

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

        public JourneyStatus Status {
            get;
            set;
        } = JourneyStatus.Planning;

        public Country Country {
            get;
            set;
        } = null!;

        public Currency? Currency {
            get;
            set;
        }

        public ICollection<JourneyPlace> JourneyPlaces {
            get;
            set;
        } = new List<JourneyPlace>();

        public ICollection<JourneyImage> Images {
            get;
            set;
        } = new List<JourneyImage>();

        #endregion Properties
    }
}
