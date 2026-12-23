using System;
using System.Collections.Generic;
using Ptp.Common.Constants;

namespace Ptp.Common.Exceptions {
    [Serializable]
    public sealed class BusinessValidationException : BusinessException {
        #region Constructors

        public BusinessValidationException(string messageKey, string message, IReadOnlyList<FieldError> fieldErrors)
            : base(ErrorCodes.VALIDATION_FAILED, messageKey, message) {
            FieldErrors = fieldErrors ?? Array.Empty<FieldError>();
        }

        #endregion Constructors

        #region Properties

        public IReadOnlyList<FieldError> FieldErrors {
            get;
        }

        #endregion Properties
    }
}
