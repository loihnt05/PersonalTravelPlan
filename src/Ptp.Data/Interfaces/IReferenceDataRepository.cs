using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Ptp.Data.Entities;

namespace Ptp.Data.Interfaces {
    public interface IReferenceDataRepository {
        #region Methods

        Task<IReadOnlyList<Country>> GetAllCountriesAsync(
            bool useFrenchOrder,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Currency>> GetAllCurrenciesAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Place>> GetPlacesByCountryIdAsync(
            long countryId,
            bool useFrenchOrder,
            CancellationToken cancellationToken = default);

        Task<bool> CountryExistsAsync(long countryId, CancellationToken cancellationToken = default);

        Task<bool> CurrencyExistsAsync(long currencyId, CancellationToken cancellationToken = default);

        Task<int> CountValidPlacesForCountryAsync(
            long countryId,
            IReadOnlyCollection<long> placeIds,
            CancellationToken cancellationToken = default);

        #endregion Methods
    }
}
