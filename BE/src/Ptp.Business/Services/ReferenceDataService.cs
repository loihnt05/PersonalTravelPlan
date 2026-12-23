using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Ptp.Business.Dtos.Reference;
using Ptp.Business.Interfaces;
using Ptp.Common.Enums;
using Ptp.Common.Interfaces;
using Ptp.Data.Entities;
using Ptp.Data.Interfaces;

namespace Ptp.Business.Services {
    public sealed class ReferenceDataService : IReferenceDataService {
        #region Fields

        private readonly IReferenceDataRepository m_referenceDataRepository;
        private readonly IMessageLocalizer m_localizer;

        #endregion Fields

        #region Constructors

        public ReferenceDataService(IReferenceDataRepository referenceDataRepository, IMessageLocalizer localizer) {
            m_referenceDataRepository = referenceDataRepository;
            m_localizer = localizer;
        }

        #endregion Constructors

        #region Methods

        public async Task<ReferenceDataDto> GetReferenceDataAsync(
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            bool isFrench = m_localizer.IsFrench(culture);
            IReadOnlyList<Country> countries = await m_referenceDataRepository.GetAllCountriesAsync(
                isFrench,
                cancellationToken);
            IReadOnlyList<Currency> currencies = await m_referenceDataRepository.GetAllCurrenciesAsync(
                cancellationToken);

            List<CountryDto> countryDtos = new List<CountryDto>(countries.Count);
            foreach (Country country in countries) {
                countryDtos.Add(new CountryDto {
                    Id = country.Id,
                    Code = country.Code,
                    Name = isFrench ? country.NameFr : country.NameEn,
                    FlagCode = country.FlagCode
                });
            }

            List<CurrencyDto> currencyDtos = new List<CurrencyDto>(currencies.Count);
            foreach (Currency currency in currencies) {
                currencyDtos.Add(new CurrencyDto {
                    Id = currency.Id,
                    Code = currency.Code,
                    Name = isFrench ? currency.NameFr : currency.NameEn,
                    Symbol = currency.Symbol
                });
            }

            List<StatusOptionDto> statusDtos = BuildStatusOptions(culture);

            return new ReferenceDataDto {
                Countries = countryDtos,
                Currencies = currencyDtos,
                Statuses = statusDtos
            };
        }

        public async Task<IReadOnlyList<PlaceDto>> GetPlacesByCountryIdAsync(
            long countryId,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            bool isFrench = m_localizer.IsFrench(culture);
            IReadOnlyList<Place> places = await m_referenceDataRepository.GetPlacesByCountryIdAsync(
                countryId,
                isFrench,
                cancellationToken);

            if (places.Count == 0) {
                return Array.Empty<PlaceDto>();
            }

            List<PlaceDto> placeDtos = new List<PlaceDto>(places.Count);
            foreach (Place place in places) {
                placeDtos.Add(new PlaceDto {
                    Id = place.Id,
                    CountryId = place.CountryId,
                    Name = isFrench ? place.NameFr : place.NameEn
                });
            }

            return placeDtos;
        }

        private List<StatusOptionDto> BuildStatusOptions(CultureInfo culture) {
            JourneyStatus[] statuses = Enum.GetValues<JourneyStatus>();
            List<StatusOptionDto> options = new List<StatusOptionDto>(statuses.Length);

            foreach (JourneyStatus status in statuses) {
                options.Add(new StatusOptionDto {
                    Value = status.ToString(),
                    Label = m_localizer.GetStatusLabel(status, culture)
                });
            }

            return options;
        }

        #endregion Methods
    }
}
