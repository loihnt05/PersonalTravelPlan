namespace Ptp.Data.Entities {
    public sealed class JourneyImage : BaseEntity {
        #region Properties

        public long JourneyId {
            get;
            set;
        }

        public string OriginalFileName {
            get;
            set;
        } = string.Empty;

        public string StoredFileName {
            get;
            set;
        } = string.Empty;

        public string ContentType {
            get;
            set;
        } = string.Empty;

        public long FileSize {
            get;
            set;
        }

        public int DisplayOrder {
            get;
            set;
        }

        public Journey Journey {
            get;
            set;
        } = null!;

        #endregion Properties
    }
}
