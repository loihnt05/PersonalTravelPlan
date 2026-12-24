using System;
using Ptp.Common.Constants;

namespace Ptp.Common.Exceptions {
    [Serializable]
    public sealed class InvalidFileUploadException : BusinessException {
        #region Constructors

        public InvalidFileUploadException(
            string fileName,
            string messageKey,
            string message,
            params object[] messageArgs)
            : base(ErrorCodes.INVALID_FILE_UPLOAD, messageKey, message, messageArgs) {
            FileName = fileName;
        }

        #endregion Constructors

        #region Properties

        public string FileName {
            get;
        }

        #endregion Properties
    }
}
