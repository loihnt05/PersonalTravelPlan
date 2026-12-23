using System;
using Ptp.Common.Constants;

namespace Ptp.Common.Exceptions {
    [Serializable]
    public sealed class JourneyNotFoundException : BusinessException {
        #region Constructors

        public JourneyNotFoundException(long journeyId)
            : base(
                ErrorCodes.JOURNEY_NOT_FOUND,
                LocalizationKeys.ERROR_JOURNEY_NOT_FOUND,
                $"Journey with identifier {journeyId} was not found.",
                journeyId) {
            JourneyId = journeyId;
        }

        #endregion Constructors

        #region Properties

        public long JourneyId {
            get;
        }

        #endregion Properties
    }
}
