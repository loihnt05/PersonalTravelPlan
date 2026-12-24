using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Moq;
using NUnit.Framework;
using Ptp.Business.Dtos.Reference;
using Ptp.Business.Mapping;
using Ptp.Business.Services;
using Ptp.Common.Localization;
using Ptp.Data.Entities;
using Ptp.Data.Interfaces;

namespace Ptp.Business.Tests.Services {
    [TestFixture]
    public sealed class ReferenceDataServiceTests {
        #region Fields

        private Mock<IReferenceDataRepository> m_repositoryMock = null!;
        private ReferenceDataService m_service = null!;

        #endregion Fields

        #region Methods

        [SetUp]
        public void SetUp() {
            m_repositoryMock = new Mock<IReferenceDataRepository>();
            MapperConfiguration mapperConfig = new MapperConfiguration(cfg => {
                cfg.AddProfile<ReferenceDataMappingProfile>();
            });
            IMapper mapper = mapperConfig.CreateMapper();
            m_service = new ReferenceDataService(
                m_repositoryMock.Object,
                new ResourceMessageLocalizer(),
                mapper);
        }

        [Test]
        public async Task GetReferenceDataAsync_BR001_InEnglish_MapsCountriesCurrenciesAndStatusLabels() {
            m_repositoryMock
                .Setup(repository => repository.GetAllCountriesAsync(false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Country> {
                    new Country { Id = 1, Code = "CH", NameEn = "Switzerland", NameFr = "Suisse", FlagCode = "ch" },
                    new Country { Id = 2, Code = "US", NameEn = "United States", NameFr = "États-Unis", FlagCode = "us" }
                });
            m_repositoryMock
                .Setup(repository => repository.GetAllCurrenciesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Currency> {
                    new Currency { Id = 1, Code = "CHF", NameEn = "Swiss Franc", NameFr = "Franc suisse", Symbol = "CHF" },
                    new Currency { Id = 2, Code = "USD", NameEn = "US Dollar", NameFr = "Dollar américain", Symbol = "$" }
                });

            ReferenceDataDto result = await m_service.GetReferenceDataAsync(new CultureInfo("en"));

            Assert.That(result.Countries.Count, Is.EqualTo(2));
            Assert.That(result.Countries[0].Code, Is.EqualTo("CH"));
            Assert.That(result.Countries[0].Name, Is.EqualTo("Switzerland"));
            Assert.That(result.Countries[0].FlagCode, Is.EqualTo("ch"));
            Assert.That(result.Countries[1].Name, Is.EqualTo("United States"));

            Assert.That(result.Currencies.Count, Is.EqualTo(2));
            Assert.That(result.Currencies[0].Name, Is.EqualTo("Swiss Franc"));
            Assert.That(result.Currencies[1].Symbol, Is.EqualTo("$"));

            Assert.That(result.Statuses.Count, Is.EqualTo(3));
            Assert.That(result.Statuses[0].Value, Is.EqualTo("Planning"));
            Assert.That(result.Statuses[0].Label, Is.EqualTo("Planning"));
            Assert.That(result.Statuses[1].Value, Is.EqualTo("InProgress"));
            Assert.That(result.Statuses[1].Label, Is.EqualTo("In progress"));
            Assert.That(result.Statuses[2].Value, Is.EqualTo("Finished"));
            Assert.That(result.Statuses[2].Label, Is.EqualTo("Finished"));
        }

        [TestCase("fr")]
        [TestCase("fr-CH")]
        public async Task GetReferenceDataAsync_InFrench_MapsLocalizedCountriesCurrenciesAndStatuses(
            string cultureName) {
            m_repositoryMock
                .Setup(repository => repository.GetAllCountriesAsync(true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Country> {
                    new Country { Id = 1, Code = "CH", NameEn = "Switzerland", NameFr = "Suisse", FlagCode = "ch" }
                });
            m_repositoryMock
                .Setup(repository => repository.GetAllCurrenciesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Currency> {
                    new Currency { Id = 1, Code = "CHF", NameEn = "Swiss Franc", NameFr = "Franc suisse", Symbol = "CHF" }
                });

            ReferenceDataDto result = await m_service.GetReferenceDataAsync(new CultureInfo(cultureName));

            Assert.That(result.Countries.Count, Is.EqualTo(1));
            Assert.That(result.Countries[0].Name, Is.EqualTo("Suisse"));
            Assert.That(result.Currencies[0].Name, Is.EqualTo("Franc suisse"));
            Assert.That(result.Statuses.Count, Is.EqualTo(3));
            Assert.That(result.Statuses[0].Label, Is.EqualTo("Planifier"));
            Assert.That(result.Statuses[1].Label, Is.EqualTo("En cours"));
            Assert.That(result.Statuses[2].Label, Is.EqualTo("Terminé"));
        }

        [Test]
        public async Task GetReferenceDataAsync_WhenRepositoryReturnsEmpty_ReturnsNonNullEmptyLists() {
            m_repositoryMock
                .Setup(repository => repository.GetAllCountriesAsync(false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Country>());
            m_repositoryMock
                .Setup(repository => repository.GetAllCurrenciesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Currency>());

            ReferenceDataDto result = await m_service.GetReferenceDataAsync(new CultureInfo("en"));

            Assert.That(result.Countries, Is.Not.Null);
            Assert.That(result.Countries.Count, Is.EqualTo(0));
            Assert.That(result.Currencies, Is.Not.Null);
            Assert.That(result.Currencies.Count, Is.EqualTo(0));
            Assert.That(result.Statuses.Count, Is.EqualTo(3));
        }

        [Test]
        public async Task GetPlacesByCountryIdAsync_BR007_MapsLocalizedPlacesForSelectedCountry() {
            List<Place> places = new List<Place> {
                new Place { Id = 10, CountryId = 1, NameEn = "California", NameFr = "Californie" },
                new Place { Id = 11, CountryId = 1, NameEn = "Washington DC", NameFr = "Washington DC" }
            };

            m_repositoryMock
                .Setup(repository => repository.GetPlacesByCountryIdAsync(1, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(places);
            m_repositoryMock
                .Setup(repository => repository.GetPlacesByCountryIdAsync(1, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(places);

            IReadOnlyList<PlaceDto> enPlaces = await m_service.GetPlacesByCountryIdAsync(1, new CultureInfo("en"));
            IReadOnlyList<PlaceDto> frPlaces = await m_service.GetPlacesByCountryIdAsync(1, new CultureInfo("fr"));

            Assert.That(enPlaces.Count, Is.EqualTo(2));
            Assert.That(enPlaces[0].Id, Is.EqualTo(10));
            Assert.That(enPlaces[0].CountryId, Is.EqualTo(1));
            Assert.That(enPlaces[0].Name, Is.EqualTo("California"));

            Assert.That(frPlaces.Count, Is.EqualTo(2));
            Assert.That(frPlaces[0].Name, Is.EqualTo("Californie"));
        }

        [Test]
        public async Task GetPlacesByCountryIdAsync_BR007_ReturnsEmptyCollectionWhenNoneFound() {
            m_repositoryMock
                .Setup(repository => repository.GetPlacesByCountryIdAsync(99, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Place>());

            IReadOnlyList<PlaceDto> result = await m_service.GetPlacesByCountryIdAsync(99, new CultureInfo("en"));

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Count, Is.EqualTo(0));
        }

        #endregion Methods
    }
}