using System;
using System.Collections.Generic;
using System.Linq;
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

        #endregion Properties

        #region Methods

        public void SyncPlaces(IEnumerable<long>? requestedPlaceIds) {
            HashSet<long> targetIds = new HashSet<long>(requestedPlaceIds ?? Enumerable.Empty<long>());

            foreach (JourneyPlace existing in JourneyPlaces.ToList()) {
                bool isStillRequested = targetIds.Remove(existing.PlaceId);
                if (!isStillRequested) {
                    JourneyPlaces.Remove(existing);
                }
            }

            foreach (long placeId in targetIds) {
                JourneyPlaces.Add(new JourneyPlace {
                    Journey = this,
                    PlaceId = placeId
                });
            }
        }

        #endregion Methods
    }
}
