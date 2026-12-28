namespace Ptp.Business.Dtos.Journeys {
    public sealed class UpdateJourneyRequestDto : CreateJourneyRequestDto {
        #region Properties

        public byte[]? RowVersion {
            get;
            set;
        }

        #endregion Properties
    }
}
