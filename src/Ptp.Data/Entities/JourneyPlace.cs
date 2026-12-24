namespace Ptp.Data.Entities {
    public sealed class JourneyPlace {
        #region Properties

        public long JourneyId {
            get;
            set;
        }

        public long PlaceId {
            get;
            set;
        }

        public Journey Journey {
            get;
            set;
        } = null!;

        public Place Place {
            get;
            set;
        } = null!;

        #endregion Properties
    }
}
