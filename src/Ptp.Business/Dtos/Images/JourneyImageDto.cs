namespace Ptp.Business.Dtos.Images {
    public sealed class JourneyImageDto {
        #region Properties

        public long Id {
            get;
            set;
        }

        public string OriginalFileName {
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

        public string Url {
            get;
            set;
        } = string.Empty;

        #endregion Properties
    }
}
