namespace Ptp.Business.Dtos.Reference {
    public sealed class PlaceDto {
        #region Properties

        public long Id {
            get;
            set;
        }

        public long CountryId {
            get;
            set;
        }

        public string Name {
            get;
            set;
        } = string.Empty;

        #endregion Properties
    }
}
