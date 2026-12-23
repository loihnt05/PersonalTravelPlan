using System.Collections.Generic;

namespace Ptp.Business.Dtos.Journeys {
    public sealed class BulkDeleteJourneysRequestDto {
        #region Properties

        public List<DeleteJourneyItemDto> Items {
            get;
            set;
        } = new List<DeleteJourneyItemDto>();

        #endregion Properties
    }
}
