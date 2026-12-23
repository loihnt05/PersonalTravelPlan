using System;
using System.Collections.Generic;

namespace Ptp.Api.Models {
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
