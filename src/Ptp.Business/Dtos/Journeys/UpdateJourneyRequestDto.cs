namespace Ptp.Business.Dtos.Journeys {
    public sealed class UpdateJourneyRequestDto : CreateJourneyRequestDto {
        #region Properties

        public string RowVersion {
            get;
            set;
        } = string.Empty;

        #endregion Properties
    }
}
