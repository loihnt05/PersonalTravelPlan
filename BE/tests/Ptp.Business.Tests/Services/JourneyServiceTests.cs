using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Interfaces;
using Ptp.Business.Services;
using Ptp.Business.Validators;
using Ptp.Common.Constants;
using Ptp.Common.Enums;
using Ptp.Common.Exceptions;
using Ptp.Common.Helpers;
using Ptp.Common.Interfaces;
using Ptp.Common.Localization;
using Ptp.Data.Entities;
using Ptp.Data.Interfaces;

namespace Ptp.Business.Tests.Services {
    [TestFixture]
    public sealed class JourneyServiceTests {
        #region Fields

        private static readonly byte[] s_rowVersionV1 = new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 };
        private static readonly byte[] s_rowVersionV2 = new byte[] { 0, 0, 0, 0, 0, 0, 0, 2 };

        private Mock<IJourneyRepository> m_repositoryMock = null!;
        private Mock<IReferenceDataRepository> m_referenceDataRepositoryMock = null!;
        private Mock<IUnitOfWork> m_unitOfWorkMock = null!;
        private IMessageLocalizer m_localizer = null!;
        private IJourneyValidator m_validator = null!;
        private JourneyService m_service = null!;

        #endregion Fields

        #region Methods

        [SetUp]
        public void SetUp() {
            m_repositoryMock = new Mock<IJourneyRepository>();
            m_referenceDataRepositoryMock = new Mock<IReferenceDataRepository>();
            m_unitOfWorkMock = new Mock<IUnitOfWork>();
            m_localizer = new ResourceMessageLocalizer();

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

            m_validator = new JourneyValidator(m_referenceDataRepositoryMock.Object, m_localizer);

            m_service = new JourneyService(
                m_repositoryMock.Object,
                m_unitOfWorkMock.Object,
                m_validator,
                m_localizer,
                NullLogger<JourneyService>.Instance);
        }

        [Test]
        public async Task CreateAsync_BR008_WhenValidRequest_TrimsFieldsSyncsUniquePlacesCommitsAndReturnsDetail() {
            CreateJourneyRequestDto request = CreateValidCreateRequest();
            request.Name = "  Summer Vacation  ";
            request.Description = "  Visiting central Vietnam  ";
            request.PlaceIds = new List<long> { 10, 11, 10 };

            Journey? addedJourney = null;
            m_repositoryMock
                .Setup(repository => repository.AddAsync(It.IsAny<Journey>(), It.IsAny<CancellationToken>()))
                .Callback<Journey, CancellationToken>((journey, _) => {
                    journey.Id = 42;
                    addedJourney = journey;
                })
                .Returns(Task.CompletedTask);

            Journey persisted = CreateJourneyEntity(42, JourneyStatus.Planning, s_rowVersionV1);
            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(42, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(persisted);

            JourneyDetailDto result = await m_service.CreateAsync(request, new CultureInfo("en"));

            Assert.That(addedJourney, Is.Not.Null);
            Assert.That(addedJourney!.Name, Is.EqualTo("Summer Vacation"));
            Assert.That(addedJourney.Description, Is.EqualTo("Visiting central Vietnam"));
            Assert.That(addedJourney.CountryId, Is.EqualTo(1));
            Assert.That(addedJourney.CurrencyId, Is.EqualTo(1));
            Assert.That(addedJourney.Amount, Is.EqualTo(1500.50m));
            Assert.That(addedJourney.DurationDay, Is.EqualTo(5));
            Assert.That(addedJourney.DurationNight, Is.EqualTo(4));
            Assert.That(addedJourney.Status, Is.EqualTo(JourneyStatus.Planning));
            Assert.That(addedJourney.JourneyPlaces.Select(jp => jp.PlaceId).OrderBy(id => id), Is.EqualTo(new long[] { 10, 11 }));

            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            Assert.That(result.Id, Is.EqualTo(42));
            Assert.That(result.RowVersion, Is.EqualTo(RowVersionHelper.Encode(s_rowVersionV1)));
            Assert.That(result.Status, Is.EqualTo("Planning"));
            Assert.That(result.StatusLabel, Is.EqualTo("Planning"));
        }

        [Test]
        public void CreateAsync_BR002_WhenRequiredFieldsMissing_ThrowsLocalizedErrorsAndDoesNotStartTransaction() {
            CreateJourneyRequestDto emptyRequest = new CreateJourneyRequestDto {
                Name = "   ",
                Description = "   "
            };

            BusinessValidationException? enEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(emptyRequest, new CultureInfo("en")));

            Assert.That(enEx, Is.Not.Null);
            Assert.That(enEx!.Message, Is.EqualTo("Please fill all required fields."));
            Assert.That(enEx.FieldErrors.Any(error => error.Field == "name" && error.Message == "Name is required."), Is.True);
            Assert.That(enEx.FieldErrors.Any(error => error.Field == "description"), Is.True);
            Assert.That(enEx.FieldErrors.Any(error => error.Field == "countryId"), Is.True);
            Assert.That(enEx.FieldErrors.Any(error => error.Field == "startDate"), Is.True);
            Assert.That(enEx.FieldErrors.Any(error => error.Field == "status"), Is.True);

            BusinessValidationException? frEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(emptyRequest, new CultureInfo("fr")));

            Assert.That(frEx, Is.Not.Null);
            Assert.That(frEx!.Message, Is.EqualTo("Veuillez remplir tous les champs obligatoires"));
            Assert.That(frEx.FieldErrors.Any(error => error.Field == "name" && error.Message == "Nom est obligatoire"), Is.True);

            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            m_repositoryMock.Verify(repo => repo.AddAsync(It.IsAny<Journey>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void CreateAsync_BR002_WhenMaxLengthExceededOrNullCharacterPresent_ThrowsValidationException() {
            CreateJourneyRequestDto tooLongRequest = CreateValidCreateRequest();
            tooLongRequest.Name = new string('N', ValidationConstants.MAX_NAME_LENGTH + 1);
            tooLongRequest.Description = new string('D', ValidationConstants.MAX_DESCRIPTION_LENGTH + 1);

            BusinessValidationException? maxLenEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(tooLongRequest, new CultureInfo("en")));

            Assert.That(maxLenEx, Is.Not.Null);
            Assert.That(maxLenEx!.FieldErrors.Any(error => error.Field == "name"), Is.True);
            Assert.That(maxLenEx.FieldErrors.Any(error => error.Field == "description"), Is.True);

            CreateJourneyRequestDto nullCharRequest = CreateValidCreateRequest();
            nullCharRequest.Name = "Trip\0Name";
            nullCharRequest.Description = "Desc\0Text";

            BusinessValidationException? nullCharEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(nullCharRequest, new CultureInfo("en")));

            Assert.That(nullCharEx, Is.Not.Null);
            Assert.That(nullCharEx!.FieldErrors.Any(error => error.Field == "name"), Is.True);
            Assert.That(nullCharEx.FieldErrors.Any(error => error.Field == "description"), Is.True);
            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestCase(0)]
        [TestCase(-2)]
        public void CreateAsync_BR003_WhenEndDateNotGreaterThanStartDate_ThrowsLocalizedEndDateError(int dayOffset) {
            CreateJourneyRequestDto request = CreateValidCreateRequest();
            request.StartDate = new DateOnly(2026, 7, 10);
            request.EndDate = request.StartDate.Value.AddDays(dayOffset);

            BusinessValidationException? enEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("en")));

            Assert.That(enEx, Is.Not.Null);
            Assert.That(
                enEx!.FieldErrors.Any(error =>
                    error.Field == "endDate" && error.Message == "End date must be greater than Start date."),
                Is.True);

            BusinessValidationException? frEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("fr")));

            Assert.That(frEx, Is.Not.Null);
            Assert.That(
                frEx!.FieldErrors.Any(error =>
                    error.Field == "endDate" && error.Message == "Date de debút doit être supérieur à Date de fin"),
                Is.True);

            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void CreateAsync_BR004_WhenDurationDayOrNightNotPositive_ThrowsLocalizedError() {
            CreateJourneyRequestDto request = CreateValidCreateRequest();
            request.DurationDay = 0;
            request.DurationNight = -1;

            BusinessValidationException? enEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("en")));

            Assert.That(enEx, Is.Not.Null);
            Assert.That(
                enEx!.FieldErrors.Any(error =>
                    error.Field == "durationDay" && error.Message == "Value must be greater than 0."),
                Is.True);
            Assert.That(
                enEx.FieldErrors.Any(error =>
                    error.Field == "durationNight" && error.Message == "Value must be greater than 0."),
                Is.True);

            BusinessValidationException? frEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("fr")));

            Assert.That(frEx, Is.Not.Null);
            Assert.That(
                frEx!.FieldErrors.Any(error =>
                    error.Field == "durationDay" && error.Message == "La valeur doit être supérieure à 0"),
                Is.True);
            Assert.That(
                frEx.FieldErrors.Any(error =>
                    error.Field == "durationNight" && error.Message == "La valeur doit être supérieure à 0"),
                Is.True);

            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestCase(5, 3)]
        [TestCase(2, 4)]
        public void CreateAsync_BR004_WhenDurationDayNightDistanceExceedsOne_ThrowsLocalizedError(
            int durationDay,
            int durationNight) {
            CreateJourneyRequestDto request = CreateValidCreateRequest();
            request.StartDate = new DateOnly(2026, 7, 1);
            request.EndDate = new DateOnly(2026, 7, 10);
            request.DurationDay = durationDay;
            request.DurationNight = durationNight;

            BusinessValidationException? enEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("en")));

            Assert.That(enEx, Is.Not.Null);
            Assert.That(
                enEx!.FieldErrors.Any(error => error.Field == "duration" && error.Message == "Value is invalid."),
                Is.True);

            BusinessValidationException? frEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("fr")));

            Assert.That(frEx, Is.Not.Null);
            Assert.That(
                frEx!.FieldErrors.Any(error =>
                    error.Field == "duration" && error.Message == "La valeur n'est pas valide"),
                Is.True);

            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestCase(3, 3)]
        [TestCase(3, 2)]
        [TestCase(2, 3)]
        public async Task CreateAsync_BR004_BR005_WhenDurationWithinValidBounds_Succeeds(
            int durationDay,
            int durationNight) {
            CreateJourneyRequestDto request = CreateValidCreateRequest();
            request.StartDate = new DateOnly(2026, 7, 1);
            request.EndDate = new DateOnly(2026, 7, 3);
            request.DurationDay = durationDay;
            request.DurationNight = durationNight;

            m_repositoryMock
                .Setup(repository => repository.AddAsync(It.IsAny<Journey>(), It.IsAny<CancellationToken>()))
                .Callback<Journey, CancellationToken>((journey, _) => journey.Id = 50)
                .Returns(Task.CompletedTask);
            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(50, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateJourneyEntity(50, JourneyStatus.Planning, s_rowVersionV1));

            JourneyDetailDto result = await m_service.CreateAsync(request, new CultureInfo("en"));

            Assert.That(result.Id, Is.EqualTo(50));
            m_unitOfWorkMock.Verify(uow => uow.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void CreateAsync_BR005_WhenDurationExceedsStartEndDateSpan_ThrowsLocalizedMismatchErrors() {
            CreateJourneyRequestDto request = CreateValidCreateRequest();
            request.StartDate = new DateOnly(2026, 6, 1);
            request.EndDate = new DateOnly(2026, 6, 3);
            request.DurationDay = 4;
            request.DurationNight = 4;

            BusinessValidationException? enEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("en")));

            Assert.That(enEx, Is.Not.Null);
            Assert.That(
                enEx!.FieldErrors.Any(error =>
                    error.Field == "durationDay"
                    && error.Message == "Day does not match with Start date and End date."),
                Is.True);
            Assert.That(
                enEx.FieldErrors.Any(error =>
                    error.Field == "durationNight"
                    && error.Message == "Night does not match with Start date and End date."),
                Is.True);

            BusinessValidationException? frEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("fr")));

            Assert.That(frEx, Is.Not.Null);
            Assert.That(
                frEx!.FieldErrors.Any(error =>
                    error.Field == "durationDay"
                    && error.Message == "Jour n'est pas compatible avec Date de debút et Date de fin."),
                Is.True);
            Assert.That(
                frEx.FieldErrors.Any(error =>
                    error.Field == "durationNight"
                    && error.Message == "Nuit n'est pas compatible avec Date de debút et Date de fin."),
                Is.True);

            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void CreateAsync_BR007_WhenPlaceIdsDoNotBelongToCountry_ThrowsPlaceValidationError() {
            m_referenceDataRepositoryMock
                .Setup(repository => repository.CountValidPlacesForCountryAsync(
                    1,
                    It.IsAny<IReadOnlyCollection<long>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            CreateJourneyRequestDto request = CreateValidCreateRequest();
            request.PlaceIds = new List<long> { 10, 999 };

            BusinessValidationException? ex = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("en")));

            Assert.That(ex, Is.Not.Null);
            Assert.That(ex!.FieldErrors.Any(error => error.Field == "placeIds"), Is.True);
            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void CreateAsync_WhenCountryOrCurrencyNotFoundOrAmountInvalid_ThrowsValidationErrors() {
            m_referenceDataRepositoryMock
                .Setup(repository => repository.CountryExistsAsync(999, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            m_referenceDataRepositoryMock
                .Setup(repository => repository.CurrencyExistsAsync(999, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            CreateJourneyRequestDto request = CreateValidCreateRequest();
            request.CountryId = 999;
            request.CurrencyId = 999;
            request.Amount = -50m;

            BusinessValidationException? ex = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("en")));

            Assert.That(ex, Is.Not.Null);
            Assert.That(ex!.FieldErrors.Any(error => error.Field == "countryId"), Is.True);
            Assert.That(ex.FieldErrors.Any(error => error.Field == "currencyId"), Is.True);
            Assert.That(ex.FieldErrors.Any(error => error.Field == "amount"), Is.True);

            CreateJourneyRequestDto precisionRequest = CreateValidCreateRequest();
            precisionRequest.Amount = 10.123m;

            BusinessValidationException? precisionEx = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.CreateAsync(precisionRequest, new CultureInfo("en")));

            Assert.That(precisionEx, Is.Not.Null);
            Assert.That(precisionEx!.FieldErrors.Any(error => error.Field == "amount"), Is.True);
            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void CreateAsync_WhenPersistenceFails_RollsBackTransactionSafelyAndRethrowsOriginalException() {
            CreateJourneyRequestDto request = CreateValidCreateRequest();

            m_unitOfWorkMock
                .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Database unavailable"));
            m_unitOfWorkMock
                .Setup(uow => uow.RollbackTransactionAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Rollback connection lost"));

            InvalidOperationException? ex = Assert.ThrowsAsync<InvalidOperationException>(
                async () => await m_service.CreateAsync(request, new CultureInfo("en")));

            Assert.That(ex, Is.Not.Null);
            Assert.That(ex!.Message, Is.EqualTo("Database unavailable"));
            m_unitOfWorkMock.Verify(uow => uow.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task CreateAsync_WhenPostCommitReloadFails_DoesNotRollbackAndReturnsFallbackDetail() {
            CreateJourneyRequestDto request = CreateValidCreateRequest();

            m_repositoryMock
                .Setup(repository => repository.AddAsync(It.IsAny<Journey>(), It.IsAny<CancellationToken>()))
                .Callback<Journey, CancellationToken>((journey, _) => {
                    journey.Id = 77;
                    journey.RowVersion = s_rowVersionV1;
                })
                .Returns(Task.CompletedTask);
            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(77, true, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Transient read failure after commit"));

            JourneyDetailDto result = await m_service.CreateAsync(request, new CultureInfo("en"));

            Assert.That(result.Id, Is.EqualTo(77));
            Assert.That(result.RowVersion, Is.EqualTo(RowVersionHelper.Encode(s_rowVersionV1)));
            Assert.That(result.Name, Is.EqualTo("Summer travel"));
            Assert.That(result.CountryId, Is.EqualTo(1));
            Assert.That(result.PlaceIds, Is.EqualTo(new long[] { 10, 11 }));
            Assert.That(result.Status, Is.EqualTo("Planning"));
            Assert.That(result.StatusLabel, Is.EqualTo("Planning"));

            m_unitOfWorkMock.Verify(uow => uow.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task GetByIdAsync_BR010_WhenJourneyExists_ReturnsLocalizedDetailWithSortedPlaces() {
            Journey journey = CreateJourneyEntity(7, JourneyStatus.InProgress, s_rowVersionV1);
            journey.Country = new Country {
                Id = 1,
                Code = "US",
                NameEn = "United States",
                NameFr = "États-Unis",
                FlagCode = "us"
            };
            journey.JourneyPlaces = new List<JourneyPlace> {
                new JourneyPlace {
                    JourneyId = 7,
                    PlaceId = 2,
                    Place = new Place { Id = 2, CountryId = 1, NameEn = "New York", NameFr = "New York" }
                },
                new JourneyPlace {
                    JourneyId = 7,
                    PlaceId = 1,
                    Place = new Place { Id = 1, CountryId = 1, NameEn = "California", NameFr = "Californie" }
                }
            };

            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(7, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(journey);

            JourneyDetailDto enDetail = await m_service.GetByIdAsync(7, new CultureInfo("en"));
            JourneyDetailDto frDetail = await m_service.GetByIdAsync(7, new CultureInfo("fr"));

            Assert.That(enDetail.CountryName, Is.EqualTo("United States"));
            Assert.That(enDetail.Status, Is.EqualTo("InProgress"));
            Assert.That(enDetail.StatusLabel, Is.EqualTo("In progress"));
            Assert.That(enDetail.Places.Select(place => place.Name), Is.EqualTo(new string[] { "California", "New York" }));
            Assert.That(enDetail.PlaceIds, Is.EqualTo(new long[] { 1, 2 }));
            Assert.That(enDetail.CurrencyCode, Is.EqualTo("USD"));

            Assert.That(frDetail.CountryName, Is.EqualTo("États-Unis"));
            Assert.That(frDetail.StatusLabel, Is.EqualTo("En cours"));
            Assert.That(frDetail.Places.Select(place => place.Name), Is.EqualTo(new string[] { "Californie", "New York" }));
        }

        [Test]
        public void GetByIdAsync_BR010_WhenJourneyMissing_ThrowsJourneyNotFoundException() {
            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(404, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Journey?)null);

            JourneyNotFoundException? ex = Assert.ThrowsAsync<JourneyNotFoundException>(
                async () => await m_service.GetByIdAsync(404, new CultureInfo("en")));

            Assert.That(ex, Is.Not.Null);
            Assert.That(ex!.JourneyId, Is.EqualTo(404));
        }

        [Test]
        public async Task UpdateAsync_BR011_WhenValidRequest_UpdatesFieldsSyncsPlacesSetsOriginalRowVersionAndCommits() {
            Journey tracked = CreateJourneyEntity(5, JourneyStatus.Planning, s_rowVersionV1);
            tracked.JourneyPlaces = new List<JourneyPlace> {
                new JourneyPlace { JourneyId = 5, PlaceId = 10 },
                new JourneyPlace { JourneyId = 5, PlaceId = 20 }
            };

            Journey reloaded = CreateJourneyEntity(5, JourneyStatus.Finished, s_rowVersionV2);
            reloaded.Name = "Updated Trip";
            reloaded.Description = "Updated Desc";

            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(5, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(tracked);
            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(5, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(reloaded);

            UpdateJourneyRequestDto request = CreateValidUpdateRequest(s_rowVersionV1);
            request.Name = "  Updated Trip  ";
            request.Description = "  Updated Desc  ";
            request.PlaceIds = new List<long> { 20, 30, 30 };
            request.Status = JourneyStatus.Finished;

            JourneyDetailDto result = await m_service.UpdateAsync(5, request, new CultureInfo("en"));

            Assert.That(tracked.Name, Is.EqualTo("Updated Trip"));
            Assert.That(tracked.Description, Is.EqualTo("Updated Desc"));
            Assert.That(tracked.Status, Is.EqualTo(JourneyStatus.Finished));
            Assert.That(tracked.JourneyPlaces.Select(jp => jp.PlaceId).OrderBy(id => id), Is.EqualTo(new long[] { 20, 30 }));

            m_repositoryMock.Verify(
                repo => repo.SetOriginalRowVersion(tracked, It.Is<byte[]>(rv => rv.SequenceEqual(s_rowVersionV1))),
                Times.Once);
            m_repositoryMock.Verify(repo => repo.MarkModified(tracked), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            Assert.That(result.RowVersion, Is.EqualTo(RowVersionHelper.Encode(s_rowVersionV2)));
            Assert.That(result.Status, Is.EqualTo("Finished"));
        }

        [Test]
        public void UpdateAsync_BR011_WhenBusinessRulesOrRowVersionInvalid_ThrowsValidationWithoutStartingTransaction() {
            UpdateJourneyRequestDto invalidRequest = CreateValidUpdateRequest(s_rowVersionV1);
            invalidRequest.RowVersion = "not-valid-base64";
            invalidRequest.Name = string.Empty;
            invalidRequest.StartDate = new DateOnly(2026, 8, 10);
            invalidRequest.EndDate = new DateOnly(2026, 8, 5);
            invalidRequest.DurationDay = 5;
            invalidRequest.DurationNight = 2;

            BusinessValidationException? ex = Assert.ThrowsAsync<BusinessValidationException>(
                async () => await m_service.UpdateAsync(0, invalidRequest, new CultureInfo("en")));

            Assert.That(ex, Is.Not.Null);
            Assert.That(ex!.FieldErrors.Any(error => error.Field == "id"), Is.True);
            Assert.That(ex.FieldErrors.Any(error => error.Field == "rowVersion"), Is.True);
            Assert.That(ex.FieldErrors.Any(error => error.Field == "name"), Is.True);
            Assert.That(ex.FieldErrors.Any(error => error.Field == "endDate"), Is.True);
            Assert.That(ex.FieldErrors.Any(error => error.Field == "duration"), Is.True);
            m_unitOfWorkMock.Verify(uow => uow.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void UpdateAsync_WhenJourneyNotFound_RollsBackAndThrowsJourneyNotFoundException() {
            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(99, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Journey?)null);

            UpdateJourneyRequestDto request = CreateValidUpdateRequest(s_rowVersionV1);

            Assert.ThrowsAsync<JourneyNotFoundException>(
                async () => await m_service.UpdateAsync(99, request, new CultureInfo("en")));

            m_unitOfWorkMock.Verify(uow => uow.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void UpdateAsync_WhenRowVersionStaleBeforeSave_RollsBackAndThrowsConcurrentUpdateException() {
            Journey tracked = CreateJourneyEntity(5, JourneyStatus.Planning, s_rowVersionV2);
            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(5, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(tracked);

            UpdateJourneyRequestDto request = CreateValidUpdateRequest(s_rowVersionV1);

            Assert.ThrowsAsync<ConcurrentUpdateException>(
                async () => await m_service.UpdateAsync(5, request, new CultureInfo("en")));

            m_unitOfWorkMock.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            m_unitOfWorkMock.Verify(uow => uow.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void UpdateAsync_WhenDbUpdateConcurrencyOccurs_RollsBackAndThrowsConcurrentUpdateException() {
            Journey tracked = CreateJourneyEntity(5, JourneyStatus.Planning, s_rowVersionV1);
            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(5, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(tracked);
            m_unitOfWorkMock
                .Setup(unitOfWork => unitOfWork.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DbUpdateConcurrencyException("Conflict"));

            UpdateJourneyRequestDto request = CreateValidUpdateRequest(s_rowVersionV1);

            Assert.ThrowsAsync<ConcurrentUpdateException>(
                async () => await m_service.UpdateAsync(5, request, new CultureInfo("en")));

            m_unitOfWorkMock.Verify(
                unitOfWork => unitOfWork.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Test]
        public async Task UpdateAsync_WhenPostCommitReloadFails_DoesNotRollbackAndReturnsFallbackDetail() {
            Journey tracked = CreateJourneyEntity(5, JourneyStatus.Planning, s_rowVersionV1);
            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(5, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(tracked);
            m_unitOfWorkMock
                .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .Callback(() => tracked.RowVersion = s_rowVersionV2)
                .ReturnsAsync(1);
            m_repositoryMock
                .Setup(repository => repository.GetByIdWithDetailsAsync(5, true, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Transient read failure after update commit"));

            UpdateJourneyRequestDto request = CreateValidUpdateRequest(s_rowVersionV1);
            request.Name = "Committed Update";
            request.Status = JourneyStatus.InProgress;

            JourneyDetailDto result = await m_service.UpdateAsync(5, request, new CultureInfo("en"));

            Assert.That(result.Id, Is.EqualTo(5));
            Assert.That(result.RowVersion, Is.EqualTo(RowVersionHelper.Encode(s_rowVersionV2)));
            Assert.That(result.Name, Is.EqualTo("Committed Update"));
            Assert.That(result.CountryName, Is.EqualTo("Vietnam"));
            Assert.That(result.CurrencyCode, Is.EqualTo("USD"));
            Assert.That(result.PlaceIds, Is.EqualTo(new long[] { 10 }));
            Assert.That(result.Status, Is.EqualTo("InProgress"));
            Assert.That(result.StatusLabel, Is.EqualTo("In progress"));

            m_unitOfWorkMock.Verify(uow => uow.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            m_unitOfWorkMock.Verify(uow => uow.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        private static CreateJourneyRequestDto CreateValidCreateRequest() {
            return new CreateJourneyRequestDto {
                Name = "Summer travel",
                Description = "Trip across Vietnam",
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

        private static UpdateJourneyRequestDto CreateValidUpdateRequest(byte[] rowVersion) {
            return new UpdateJourneyRequestDto {
                RowVersion = RowVersionHelper.Encode(rowVersion),
                Name = "Updated travel",
                Description = "Updated description",
                CountryId = 1,
                PlaceIds = new List<long> { 10 },
                StartDate = new DateOnly(2026, 7, 1),
                EndDate = new DateOnly(2026, 7, 5),
                CurrencyId = 1,
                Amount = 2000m,
                DurationDay = 5,
                DurationNight = 4,
                Status = JourneyStatus.Planning
            };
        }

        private static Journey CreateJourneyEntity(long id, JourneyStatus status, byte[] rowVersion) {
            return new Journey {
                Id = id,
                RowVersion = rowVersion,
                Name = "Sample Journey",
                Description = "Sample Description",
                CountryId = 1,
                Country = new Country {
                    Id = 1,
                    Code = "VN",
                    NameEn = "Vietnam",
                    NameFr = "Vietnam",
                    FlagCode = "vn"
                },
                CurrencyId = 1,
                Currency = new Currency {
                    Id = 1,
                    Code = "USD",
                    NameEn = "US Dollar",
                    NameFr = "Dollar américain",
                    Symbol = "$"
                },
                StartDate = new DateOnly(2026, 7, 1),
                EndDate = new DateOnly(2026, 7, 5),
                Amount = 1500.50m,
                DurationDay = 5,
                DurationNight = 4,
                Status = status,
                JourneyPlaces = new List<JourneyPlace>()
            };
        }

        #endregion Methods
    }
}