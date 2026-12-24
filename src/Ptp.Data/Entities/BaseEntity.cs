using System;

namespace Ptp.Data.Entities {
    public abstract class BaseEntity {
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