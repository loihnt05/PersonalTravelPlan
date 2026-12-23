using System;
using System.Collections.Generic;

namespace Ptp.Business.Dtos.Reference {
    public sealed class ReferenceDataDto {
        #region Properties

        public IReadOnlyList<CountryDto> Countries {
            get;
            set;
        } = Array.Empty<CountryDto>();

        public IReadOnlyList<CurrencyDto> Currencies {
            get;
            set;
        } = Array.Empty<CurrencyDto>();

        public IReadOnlyList<StatusOptionDto> Statuses {
            get;
            set;
        } = Array.Empty<StatusOptionDto>();

        #endregion Properties
    }
}
