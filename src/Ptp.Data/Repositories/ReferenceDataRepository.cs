using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Ptp.Data.Context;
using Ptp.Data.Entities;
using Ptp.Data.Interfaces;

namespace Ptp.Data.Repositories {
    public sealed class ReferenceDataRepository : IReferenceDataRepository {
        #region Fields

        private readonly PtpDbContext m_dbContext;

        #endregion Fields

        #region Constructors

        public ReferenceDataRepository(PtpDbContext dbContext) {
            m_dbContext = dbContext;
        }

        #endregion Constructors

        #region Methods

        public async Task<IReadOnlyList<Country>> GetAllCountriesAsync(
            bool useFrenchOrder,
            CancellationToken cancellationToken = default) {
            IQueryable<Country> query = m_dbContext.Countries.AsNoTracking();
            if (useFrenchOrder) {
                query = query.OrderBy(country => country.NameFr);
            } else {
                query = query.OrderBy(country => country.NameEn);
            }

            List<Country> countries = await query.ToListAsync(cancellationToken);
            return countries;
        }

        public async Task<IReadOnlyList<Currency>> GetAllCurrenciesAsync(
            CancellationToken cancellationToken = default) {
            List<Currency> currencies = await m_dbContext.Currencies
                .AsNoTracking()
                .OrderBy(currency => currency.Code)
                .ToListAsync(cancellationToken);

            return currencies;
        }

        public async Task<IReadOnlyList<Place>> GetPlacesByCountryIdAsync(
            long countryId,
            bool useFrenchOrder,
            CancellationToken cancellationToken = default) {
            IQueryable<Place> query = m_dbContext.Places
                .AsNoTracking()
                .Where(place => place.CountryId == countryId);

            if (useFrenchOrder) {
                query = query.OrderBy(place => place.NameFr);
            } else {
                query = query.OrderBy(place => place.NameEn);
            }

            List<Place> places = await query.ToListAsync(cancellationToken);
            return places;
        }

        public Task<bool> CountryExistsAsync(long countryId, CancellationToken cancellationToken = default) {
            return m_dbContext.Countries
                .AsNoTracking()
                .AnyAsync(country => country.Id == countryId, cancellationToken);
        }

        public Task<bool> CurrencyExistsAsync(long currencyId, CancellationToken cancellationToken = default) {
            return m_dbContext.Currencies
                .AsNoTracking()
                .AnyAsync(currency => currency.Id == currencyId, cancellationToken);
        }

        public async Task<int> CountValidPlacesForCountryAsync(
            long countryId,
            IReadOnlyCollection<long> placeIds,
            CancellationToken cancellationToken = default) {
            bool hasPlaceIds = placeIds != null && placeIds.Count > 0;
            if (!hasPlaceIds) {
                return 0;
            }

            int validCount = await m_dbContext.Places
                .AsNoTracking()
                .Where(place => place.CountryId == countryId && placeIds!.Contains(place.Id))
                .CountAsync(cancellationToken);

            return validCount;
        }

        #endregion Methods
    }
}
