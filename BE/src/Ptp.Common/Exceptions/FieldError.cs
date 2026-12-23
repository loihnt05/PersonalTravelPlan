using System;

namespace Ptp.Common.Exceptions {
    [Serializable]
    public sealed class FieldError {
        #region Constructors

        public FieldError(string field, string message) {
            Field = field;
            Message = message;
        }

        #endregion Constructors

        #region Properties

        public string Field {
            get;
        }

        public string Message {
            get;
        }

        #endregion Properties
    }
}
