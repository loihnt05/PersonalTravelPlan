namespace Ptp.Business.Dtos.Journeys {
    public sealed class DeleteJourneyItemDto {
        #region Properties

        public long Id {
            get;
            set;
        }

        public byte[]? RowVersion {
            get;
            set;
        }

        #endregion Properties
    }
}
