using System;
using System.Collections.Generic;

namespace Ptp.Business.Dtos.Common {
    public sealed class DeleteResultDto {
        #region Properties

        public IReadOnlyList<long> DeletedIds {
            get;
            set;
        } = Array.Empty<long>();

        public int DeletedCount {
            get;
            set;
        }

        #endregion Properties
    }
}
