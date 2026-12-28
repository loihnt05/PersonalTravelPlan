using System;

namespace Ptp.Business.Dtos.Common {
    public abstract class BaseDto {
        #region Properties

        public long Id {
            get;
            set;
        }

        public byte[] RowVersion {
            get;
            set;
        } = Array.Empty<byte>();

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
