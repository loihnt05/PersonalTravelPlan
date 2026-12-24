using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Validators;
using Ptp.Common.Constants;
using Ptp.Common.Enums;
using Ptp.Common.Exceptions;
using Ptp.Common.Interfaces;
using Ptp.Common.Localization;
using Ptp.Data.Interfaces;

namespace Ptp.Business.Tests.Validators {
    [TestFixture]
    public sealed class JourneyValidatorTests {
        #region Fields

        private Mock<IReferenceDataRepository> m_referenceDataRepositoryMock = null!;
        private IMessageLocalizer m_localizer = null!;
        private JourneyValidator m_validator = null!;

        #endregion Fields

        #region Methods

        [SetUp]
        public void SetUp() {
            m_referenceDataRepositoryMock = new Mock<IReferenceDataRepository>();
            m_referenceDataRepositoryMock
                .Setup(repository => repository.CountryExistsAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            m_referenceDataRepositoryMock
                .Setup(repository => repository.CurrencyExistsAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            m_referenceDataRepositoryMock
                .Setup(repository => repository.CountValidPlacesForCountryAsync(
                    1,
                    It.IsAny<IReadOnlyCollection<long>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((long _, IReadOnlyCollection<long> placeIds, CancellationToken _) => placeIds.Count);

            m_localizer = new ResourceMessageLocalizer();
            m_validator = new JourneyValidator(m_referenceDataRepositoryMock.Object, m_localizer);
        }

        [Test]
        public void ValidateCreateAsync_WhenAllRequiredFieldsMissing_ThrowsLocalizedErrorsInEnglish() {
            CreateJourneyRequestDto request = new CreateJourneyRequestDto();
            CultureInfo englishCulture = new CultureInfo("en");

            BusinessValidationException? exception = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateCreateAsync(request, englishCulture));

            Assert.That(exception, Is.Not.Null);
            Assert.That(exception!.Message, Is.EqualTo("Please fill all required fields."));
            Assert.That(
                exception.FieldErrors.Any(error => error.Field == "name" && error.Message == "Name is required."),
                Is.True);
            Assert.That(exception.FieldErrors.Any(error => error.Field == "description"), Is.True);
            Assert.That(exception.FieldErrors.Any(error => error.Field == "countryId"), Is.True);
            Assert.That(exception.FieldErrors.Any(error => error.Field == "startDate"), Is.True);
            Assert.That(exception.FieldErrors.Any(error => error.Field == "status"), Is.True);
        }

        [Test]
        public void ValidateCreateAsync_WhenMaxLengthOrNullByteViolated_ThrowsValidationErrors() {
            CreateJourneyRequestDto longRequest = CreateValidRequest();
            longRequest.Name = new string('A', ValidationConstants.MAX_NAME_LENGTH + 1);
            longRequest.Description = new string('B', ValidationConstants.MAX_DESCRIPTION_LENGTH + 1);

            BusinessValidationException? longException = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateCreateAsync(longRequest, new CultureInfo("en")));

            Assert.That(longException, Is.Not.Null);
            Assert.That(longException!.FieldErrors.Any(error => error.Field == "name"), Is.True);
            Assert.That(longException.FieldErrors.Any(error => error.Field == "description"), Is.True);

            CreateJourneyRequestDto nullByteRequest = CreateValidRequest();
            nullByteRequest.Name = "Trip\0Inject";
            nullByteRequest.Description = "Desc\0Inject";

            BusinessValidationException? nullByteException = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateCreateAsync(nullByteRequest, new CultureInfo("en")));

            Assert.That(nullByteException, Is.Not.Null);
            Assert.That(nullByteException!.FieldErrors.Any(error => error.Field == "name"), Is.True);
            Assert.That(nullByteException.FieldErrors.Any(error => error.Field == "description"), Is.True);
        }

        [Test]
        public void ValidateCreateAsync_WhenEndDateNotGreaterThanStartDate_ThrowsVerbatimFrenchMessage() {
            CreateJourneyRequestDto request = CreateValidRequest();
            request.StartDate = new DateOnly(2026, 5, 10);
            request.EndDate = new DateOnly(2026, 5, 10);
            CultureInfo frenchCulture = new CultureInfo("fr");

            BusinessValidationException? exception = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateCreateAsync(request, frenchCulture));

            Assert.That(exception, Is.Not.Null);
            Assert.That(exception!.Message, Is.EqualTo("Veuillez remplir tous les champs obligatoires"));
            Assert.That(
                exception.FieldErrors.Any(error => error.Field == "endDate"
                    && error.Message == "Date de debút doit être supérieur à Date de fin"),
                Is.True);
        }

        [Test]
        public void ValidateCreateAsync_WhenDurationZeroOrDistanceGreaterThanOne_ThrowsValidationErrors() {
            CreateJourneyRequestDto zeroDurationRequest = CreateValidRequest();
            zeroDurationRequest.DurationDay = 0;
            zeroDurationRequest.DurationNight = 0;

            BusinessValidationException? zeroException = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateCreateAsync(zeroDurationRequest, new CultureInfo("en")));

            Assert.That(zeroException, Is.Not.Null);
            Assert.That(
                zeroException!.FieldErrors.Any(
                    error => error.Field == "durationDay" && error.Message == "Value must be greater than 0."),
                Is.True);
            Assert.That(
                zeroException.FieldErrors.Any(
                    error => error.Field == "durationNight" && error.Message == "Value must be greater than 0."),
                Is.True);

            CreateJourneyRequestDto invalidDistanceRequest = CreateValidRequest();
            invalidDistanceRequest.DurationDay = 5;
            invalidDistanceRequest.DurationNight = 2;

            BusinessValidationException? distanceException = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateCreateAsync(invalidDistanceRequest, new CultureInfo("en")));

            Assert.That(distanceException, Is.Not.Null);
            Assert.That(
                distanceException!.FieldErrors.Any(
                    error => error.Field == "duration" && error.Message == "Value is invalid."),
                Is.True);
        }

        [Test]
        public void ValidateCreateAsync_WhenDurationExceedsDateRange_ThrowsMismatchErrors() {
            CreateJourneyRequestDto request = CreateValidRequest();
            request.StartDate = new DateOnly(2026, 6, 1);
            request.EndDate = new DateOnly(2026, 6, 3);
            request.DurationDay = 4;
            request.DurationNight = 4;

            BusinessValidationException? exception = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateCreateAsync(request, new CultureInfo("en")));

            Assert.That(exception, Is.Not.Null);
            Assert.That(
                exception!.FieldErrors.Any(error => error.Field == "durationDay"
                    && error.Message == "Day does not match with Start date and End date."),
                Is.True);
            Assert.That(
                exception.FieldErrors.Any(error => error.Field == "durationNight"
                    && error.Message == "Night does not match with Start date and End date."),
                Is.True);
        }

        [Test]
        public void ValidateCreateAsync_WhenCountryCurrencyPlaceOrAmountInvalid_ThrowsValidationErrors() {
            m_referenceDataRepositoryMock
                .Setup(repository => repository.CountryExistsAsync(999, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            m_referenceDataRepositoryMock
                .Setup(repository => repository.CurrencyExistsAsync(999, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            CreateJourneyRequestDto invalidRefRequest = CreateValidRequest();
            invalidRefRequest.CountryId = 999;
            invalidRefRequest.CurrencyId = 999;
            invalidRefRequest.Amount = -10m;

            BusinessValidationException? refException = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateCreateAsync(invalidRefRequest, new CultureInfo("en")));

            Assert.That(refException, Is.Not.Null);
            Assert.That(refException!.FieldErrors.Any(error => error.Field == "countryId"), Is.True);
            Assert.That(refException.FieldErrors.Any(error => error.Field == "currencyId"), Is.True);
            Assert.That(refException.FieldErrors.Any(error => error.Field == "amount"), Is.True);

            CreateJourneyRequestDto precisionRequest = CreateValidRequest();
            precisionRequest.Amount = 12.345m;
            BusinessValidationException? precisionEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateCreateAsync(precisionRequest, new CultureInfo("en")));
            Assert.That(precisionEx!.FieldErrors.Any(error => error.Field == "amount"), Is.True);

            m_referenceDataRepositoryMock
                .Setup(repository => repository.CountValidPlacesForCountryAsync(
                    1,
                    It.IsAny<IReadOnlyCollection<long>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);

            CreateJourneyRequestDto invalidPlaceRequest = CreateValidRequest();
            invalidPlaceRequest.PlaceIds = new List<long> { 99 };

            BusinessValidationException? placeException = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateCreateAsync(invalidPlaceRequest, new CultureInfo("en")));

            Assert.That(placeException, Is.Not.Null);
            Assert.That(placeException!.FieldErrors.Any(error => error.Field == "placeIds"), Is.True);
        }

        [Test]
        public void ValidateUpdateIdVersionAndBulkDelete_WhenInvalidIdsOrVersions_ThrowsValidationErrors() {
            UpdateJourneyRequestDto updateRequest = new UpdateJourneyRequestDto {
                RowVersion = "invalid-token",
                Name = "Trip",
                Description = "Desc",
                CountryId = 1,
                StartDate = new DateOnly(2026, 7, 1),
                Status = JourneyStatus.Planning
            };

            BusinessValidationException? updateEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_validator.ValidateUpdateAsync(0, updateRequest, new CultureInfo("en")));
            Assert.That(updateEx!.FieldErrors.Any(error => error.Field == "id"), Is.True);
            Assert.That(updateEx.FieldErrors.Any(error => error.Field == "rowVersion"), Is.True);

            BusinessValidationException? idVersionEx = Assert.Throws<BusinessValidationException>(
                () => m_validator.ValidateIdAndRowVersion(0, string.Empty, new CultureInfo("en")));
            Assert.That(idVersionEx!.FieldErrors.Count, Is.EqualTo(2));

            Assert.Throws<BusinessValidationException>(
                () => m_validator.ValidateBulkDelete(new BulkDeleteJourneysRequestDto(), new CultureInfo("en")));

            BulkDeleteJourneysRequestDto invalidBulk = new BulkDeleteJourneysRequestDto {
                Items = new List<DeleteJourneyItemDto> {
                    new DeleteJourneyItemDto { Id = -1, RowVersion = "bad" }
                }
            };
            BusinessValidationException? bulkEx = Assert.Throws<BusinessValidationException>(
                () => m_validator.ValidateBulkDelete(invalidBulk, new CultureInfo("fr")));
            Assert.That(bulkEx!.FieldErrors.Count, Is.EqualTo(2));
        }

        [Test]
        public async Task ValidateCreateAsync_WhenValid_DoesNotThrow() {
            CreateJourneyRequestDto request = CreateValidRequest();
            await m_validator.ValidateCreateAsync(request, new CultureInfo("en"));
            Assert.Pass();
        }

        [Test]
        public void ValidateSearch_WhenRangesInvertedOrNegativeOrKeywordTooLong_ThrowsValidationErrors() {
            JourneySearchRequestDto request = new JourneySearchRequestDto {
                Keyword = new string('K', ValidationConstants.MAX_NAME_LENGTH + 5),
                AmountFrom = -10,
                AmountTo = -20,
                StartDateFrom = new DateOnly(2026, 8, 10),
                StartDateTo = new DateOnly(2026, 8, 1),
                EndDateFrom = new DateOnly(2026, 9, 10),
                EndDateTo = new DateOnly(2026, 9, 1)
            };

            BusinessValidationException? exception = Assert.Throws<BusinessValidationException>(
                () => m_validator.ValidateSearch(request, new CultureInfo("en")));

            Assert.That(exception, Is.Not.Null);
            Assert.That(exception!.FieldErrors.Count, Is.EqualTo(6));
        }

        [Test]
        public void ValidateBulkDelete_WhenDuplicateIdsProvided_ThrowsLocalizedValidationError() {
            string v1 = Convert.ToBase64String(new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 });
            string v2 = Convert.ToBase64String(new byte[] { 0, 0, 0, 0, 0, 0, 0, 2 });
            BulkDeleteJourneysRequestDto request = new BulkDeleteJourneysRequestDto {
                Items = new List<DeleteJourneyItemDto> {
                    new DeleteJourneyItemDto { Id = 10, RowVersion = v1 },
                    new DeleteJourneyItemDto { Id = 10, RowVersion = v2 }
                }
            };

            BusinessValidationException? enEx = Assert.Throws<BusinessValidationException>(
                () => m_validator.ValidateBulkDelete(request, new CultureInfo("en")));

            Assert.That(enEx, Is.Not.Null);
            Assert.That(
                enEx!.FieldErrors.Any(error =>
                    error.Field == "items[1].id"
                    && error.Message == "Duplicate journey identifier is not allowed."),
                Is.True);

            BusinessValidationException? frEx = Assert.Throws<BusinessValidationException>(
                () => m_validator.ValidateBulkDelete(request, new CultureInfo("fr")));

            Assert.That(frEx, Is.Not.Null);
            Assert.That(
                frEx!.FieldErrors.Any(error =>
                    error.Field == "items[1].id"
                    && error.Message == "Les identifiants de voyage en double ne sont pas autorisés."),
                Is.True);
        }

        private static CreateJourneyRequestDto CreateValidRequest() {
            return new CreateJourneyRequestDto {
                Name = "Summer travel",
                Description = "Trip to California",
                CountryId = 1,
                PlaceIds = new List<long> { 10, 11 },
                StartDate = new DateOnly(2026, 7, 1),
                EndDate = new DateOnly(2026, 7, 5),
                CurrencyId = 1,
                Amount = 1500.50m,
                DurationDay = 5,
                DurationNight = 4,
                Status = JourneyStatus.Planning
            };
        }

        #endregion Methods
    }
}
