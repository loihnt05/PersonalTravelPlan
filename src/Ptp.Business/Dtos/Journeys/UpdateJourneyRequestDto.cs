using System.Collections.Generic;

namespace Ptp.Business.Dtos.Journeys {
    public sealed class UpdateJourneyRequestDto : CreateJourneyRequestDto {
        #region Properties

        public string RowVersion {
            get;
            set;
        } = string.Empty;

        public List<long> DeletedImageIds {
            get;
            set;
        } = new List<long>();

        #endregion Properties
    }
}
