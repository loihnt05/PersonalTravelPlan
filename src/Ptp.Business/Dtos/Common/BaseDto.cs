using System;

namespace Ptp.Business.Dtos.Common {
    public abstract class BaseDto {
        #region Properties

        public long Id {
            get;
            set;
        }

        public string RowVersion {
            get;
            set;
        } = string.Empty;

        public DateTime CreatedAt {
            get;
            set;
        }

        public DateTime UpdatedAt {
            get;
            set;
        }

        #endregion Properties
    }
}
