using System;

namespace Ptp.Common.Exceptions {
    [Serializable]
    public abstract class BusinessException : Exception {
        #region Constructors

        protected BusinessException(string errorCode, string messageKey, string message, params object[] messageArgs)
            : base(message) {
            ErrorCode = errorCode;
            MessageKey = messageKey;
            MessageArgs = messageArgs ?? Array.Empty<object>();
        }

        protected BusinessException(
            string errorCode,
            string messageKey,
            string message,
            Exception innerException,
            params object[] messageArgs)
            : base(message, innerException) {
            ErrorCode = errorCode;
            MessageKey = messageKey;
            MessageArgs = messageArgs ?? Array.Empty<object>();
        }

        #endregion Constructors

        #region Properties

        public string ErrorCode {
            get;
        }

        public string MessageKey {
            get;
        }

        public object[] MessageArgs {
            get;
        }

        #endregion Properties
    }
}
