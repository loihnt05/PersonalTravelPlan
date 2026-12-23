using System;
using Ptp.Common.Constants;

namespace Ptp.Common.Exceptions {
    [Serializable]
    public sealed class ConcurrentUpdateException : BusinessException {
        #region Constructors

        public ConcurrentUpdateException(string entityName, long entityId)
            : base(
                ErrorCodes.CONCURRENT_UPDATE,
                LocalizationKeys.ERROR_CONCURRENT_UPDATE,
                $"Concurrent modification detected for {entityName} with identifier {entityId}.",
                entityName,
                entityId) {
            EntityName = entityName;
            EntityId = entityId;
        }

        public ConcurrentUpdateException(string entityName, long entityId, Exception innerException)
            : base(
                ErrorCodes.CONCURRENT_UPDATE,
                LocalizationKeys.ERROR_CONCURRENT_UPDATE,
                $"Concurrent modification detected for {entityName} with identifier {entityId}.",
                innerException,
                entityName,
                entityId) {
            EntityName = entityName;
            EntityId = entityId;
        }

        #endregion Constructors

        #region Properties

        public string EntityName {
            get;
        }

        public long EntityId {
            get;
        }

        #endregion Properties
    }
}
