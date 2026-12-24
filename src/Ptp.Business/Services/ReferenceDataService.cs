using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Ptp.Business.Dtos.Reference;
using Ptp.Business.Interfaces;
using Ptp.Business.Mapping;
using Ptp.Common.Enums;
using Ptp.Common.Interfaces;
using Ptp.Data.Entities;
using Ptp.Data.Interfaces;

namespace Ptp.Business.Services {
    public sealed class ReferenceDataService : IReferenceDataService {
        #region Fields

        private readonly IReferenceDataRepository m_referenceDataRepository;
        private readonly IMessageLocalizer m_localizer;
        private readonly IMapper m_mapper;

        #endregion Fields

        #region Constructors

        public ReferenceDataService(
            IReferenceDataRepository referenceDataRepository,
            IMessageLocalizer localizer,
            IMapper mapper) {
            m_referenceDataRepository = referenceDataRepository;
            m_localizer = localizer;
            m_mapper = mapper;
        }

        #endregion Constructors

        #region Methods

        public async Task<ReferenceDataDto> GetReferenceDataAsync(
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            bool isFrench = m_localizer.IsFrench(culture);
            IReadOnlyList<Country> countries = await m_referenceDataRepository.GetAllCountriesAsync(cancellationToken);
            IReadOnlyList<Currency> currencies = await m_referenceDataRepository.GetAllCurrenciesAsync(
                cancellationToken);

            List<CountryDto> countryDtos = m_mapper.MapWithCulture<List<CountryDto>>(countries, isFrench)
                .OrderBy(country => country.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            List<CurrencyDto> currencyDtos = m_mapper.MapWithCulture<List<CurrencyDto>>(currencies, isFrench)
                .OrderBy(currency => currency.Code, StringComparer.OrdinalIgnoreCase)
                .ToList();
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
                cancellationToken);

            if (places.Count == 0) {
                return Array.Empty<PlaceDto>();
            }

            return m_mapper.MapWithCulture<List<PlaceDto>>(places, isFrench)
                .OrderBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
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