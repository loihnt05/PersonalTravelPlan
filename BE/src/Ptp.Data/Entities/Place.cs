using System.Collections.Generic;

namespace Ptp.Data.Entities {
    public sealed class Place : BaseEntity {
        #region Properties

        public long CountryId {
            get;
            set;
        }

        public string NameEn {
            get;
            set;
        } = string.Empty;

        public string NameFr {
            get;
            set;
        } = string.Empty;

        public Country Country {
            get;
            set;
        } = null!;

        public ICollection<JourneyPlace> JourneyPlaces {
            get;
            set;
        } = new List<JourneyPlace>();

        #endregion Properties
    }
}
