using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Ptp.Business.Dtos.Reference;

namespace Ptp.Business.Interfaces {
    public interface IReferenceDataService {
        #region Methods

        Task<ReferenceDataDto> GetReferenceDataAsync(
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<PlaceDto>> GetPlacesByCountryIdAsync(
            long countryId,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        #endregion Methods
    }
}
