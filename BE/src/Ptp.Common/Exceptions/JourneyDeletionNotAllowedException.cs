using System;
using Ptp.Common.Constants;
using Ptp.Common.Enums;

namespace Ptp.Common.Exceptions {
    [Serializable]
    public sealed class JourneyDeletionNotAllowedException : BusinessException {
        #region Constructors

        public JourneyDeletionNotAllowedException(long journeyId, JourneyStatus currentStatus)
            : base(
                ErrorCodes.JOURNEY_DELETION_NOT_ALLOWED,
                LocalizationKeys.ERROR_DELETION_NOT_ALLOWED,
                $"Journey {journeyId} cannot be deleted because its status is {currentStatus}.",
                journeyId,
                currentStatus) {
            JourneyId = journeyId;
            CurrentStatus = currentStatus;
        }

        #endregion Constructors

        #region Properties

        public long JourneyId {
            get;
        }

        public JourneyStatus CurrentStatus {
            get;
        }

        #endregion Properties
    }
}
