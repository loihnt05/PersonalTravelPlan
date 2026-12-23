namespace Ptp.Business.Dtos.Journeys {
    public sealed class DeleteJourneyItemDto {
        #region Properties

        public long Id {
            get;
            set;
        }

        public string RowVersion {
            get;
            set;
        } = string.Empty;

        #endregion Properties
    }
}
