using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ptp.Business.Dtos.Common;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Dtos.Reference;
using Ptp.Business.Interfaces;
using Ptp.Business.Options;
using Ptp.Common.Constants;
using Ptp.Common.Enums;
using Ptp.Common.Exceptions;
using Ptp.Common.Helpers;
using Ptp.Common.Interfaces;
using Ptp.Data.Entities;
using Ptp.Data.Interfaces;
using Ptp.Data.Models;

namespace Ptp.Business.Services {
    public sealed class JourneyService : IJourneyService {
        #region Fields

        private const string JOURNEY_ENTITY_NAME = "Journey";
        private const string DESCENDING_DIRECTION = "desc";

        private readonly IJourneyRepository m_journeyRepository;
        private readonly IUnitOfWork m_unitOfWork;
        private readonly IJourneyValidator m_journeyValidator;
        private readonly IMessageLocalizer m_localizer;
        private readonly SearchOptions m_searchOptions;
        private readonly ILogger<JourneyService> m_logger;

        #endregion Fields

        #region Constructors

        public JourneyService(
            IJourneyRepository journeyRepository,
            IUnitOfWork unitOfWork,
            IJourneyValidator journeyValidator,
            IMessageLocalizer localizer,
            IOptions<SearchOptions> searchOptions,
            ILogger<JourneyService> logger) {
            m_journeyRepository = journeyRepository;
            m_unitOfWork = unitOfWork;
            m_journeyValidator = journeyValidator;
            m_localizer = localizer;
            m_searchOptions = searchOptions.Value;
            m_logger = logger;
        }

        #endregion Constructors

        #region Methods

        public async Task<PagedResultDto<JourneyListItemDto>> SearchAsync(
            JourneySearchRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            m_journeyValidator.ValidateSearch(request, culture);

            int page = request.Page.HasValue && request.Page.Value > 0 ? request.Page.Value : 1;
            int requestedPageSize = request.PageSize.HasValue && request.PageSize.Value > 0
                ? request.PageSize.Value
                : m_searchOptions.DefaultPageSize;
            int pageSize = Math.Min(requestedPageSize, m_searchOptions.MaxPageSize);
            bool isFrench = m_localizer.IsFrench(culture);
            bool isDescending = DESCENDING_DIRECTION.Equals(request.SortDirection, StringComparison.OrdinalIgnoreCase);

            JourneySearchFilter filter = new JourneySearchFilter {
                Keyword = request.Keyword,
                Status = request.Status,
                CountryId = request.CountryId,
                CurrencyId = request.CurrencyId,
                AmountFrom = request.AmountFrom,
                AmountTo = request.AmountTo,
                StartDateFrom = request.StartDateFrom,
                StartDateTo = request.StartDateTo,
                EndDateFrom = request.EndDateFrom,
                EndDateTo = request.EndDateTo,
                SortBy = string.IsNullOrWhiteSpace(request.SortBy) ? JourneySortFields.START_DATE : request.SortBy,
                IsDescending = isDescending,
                UseFrenchNames = isFrench,
                Page = page,
                PageSize = pageSize,
                MaxRowsLimit = m_searchOptions.MaxSearchRows
            };

            PagedQueryResult<JourneyListProjection> queryResult = await m_journeyRepository.SearchAsync(
                filter,
                cancellationToken);

            List<JourneyListItemDto> mappedItems = new List<JourneyListItemDto>(queryResult.Items.Count);
            foreach (JourneyListProjection projection in queryResult.Items) {
                mappedItems.Add(MapListItem(projection, isFrench, culture));
            }

            int totalPages = queryResult.EffectiveTotalCount == 0
                ? 0
                : (int)Math.Ceiling(queryResult.EffectiveTotalCount / (double)pageSize);

            return new PagedResultDto<JourneyListItemDto> {
                Items = mappedItems,
                Page = page,
                PageSize = pageSize,
                TotalCount = queryResult.TotalCount,
                EffectiveTotalCount = queryResult.EffectiveTotalCount,
                TotalPages = totalPages,
                IsLimitReached = queryResult.IsLimitReached
            };
        }

        public async Task<JourneyDetailDto> GetByIdAsync(
            long journeyId,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            Journey? journey = await m_journeyRepository.GetByIdWithDetailsAsync(
                journeyId,
                asNoTracking: true,
                cancellationToken);

            if (journey == null) {
                throw new JourneyNotFoundException(journeyId);
            }

            return MapDetail(journey, culture);
        }

        public async Task<JourneyDetailDto> CreateAsync(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            await m_journeyValidator.ValidateCreateAsync(request, culture, cancellationToken);

            Journey journey = new Journey {
                Name = request.Name!.Trim(),
                Description = request.Description!.Trim(),
                CountryId = request.CountryId!.Value,
                StartDate = request.StartDate!.Value,
                EndDate = request.EndDate,
                CurrencyId = request.CurrencyId,
                Amount = request.Amount,
                DurationDay = request.DurationDay,
                DurationNight = request.DurationNight,
                Status = request.Status!.Value
            };

            SyncJourneyPlaces(journey, request.PlaceIds);

            try {
                await m_unitOfWork.BeginTransactionAsync(cancellationToken);
                await m_journeyRepository.AddAsync(journey, cancellationToken);
                await m_unitOfWork.SaveChangesAsync(cancellationToken);
                await m_unitOfWork.CommitTransactionAsync(cancellationToken);
            } catch (Exception) {
                await SafeRollbackAsync(cancellationToken);
                throw;
            }

            return await LoadDetailAfterCommitAsync(journey, culture, cancellationToken);
        }

        public async Task<JourneyDetailDto> UpdateAsync(
            long journeyId,
            UpdateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            await m_journeyValidator.ValidateUpdateAsync(journeyId, request, culture, cancellationToken);

            Journey committedJourney;
            try {
                await m_unitOfWork.BeginTransactionAsync(cancellationToken);

                Journey? journey = await m_journeyRepository.GetByIdWithDetailsAsync(
                    journeyId,
                    asNoTracking: false,
                    cancellationToken);

                if (journey == null) {
                    throw new JourneyNotFoundException(journeyId);
                }

                RowVersionHelper.TryDecode(request.RowVersion, out byte[] expectedRowVersion);
                bool isRowVersionMatch = RowVersionHelper.AreEqual(journey.RowVersion, expectedRowVersion);
                if (!isRowVersionMatch) {
                    throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, journeyId);
                }

                m_journeyRepository.SetOriginalRowVersion(journey, expectedRowVersion);

                journey.Name = request.Name!.Trim();
                journey.Description = request.Description!.Trim();
                journey.CountryId = request.CountryId!.Value;
                journey.StartDate = request.StartDate!.Value;
                journey.EndDate = request.EndDate;
                journey.CurrencyId = request.CurrencyId;
                journey.Amount = request.Amount;
                journey.DurationDay = request.DurationDay;
                journey.DurationNight = request.DurationNight;
                journey.Status = request.Status!.Value;
                m_journeyRepository.MarkModified(journey);

                SyncJourneyPlaces(journey, request.PlaceIds);

                await m_unitOfWork.SaveChangesAsync(cancellationToken);
                await m_unitOfWork.CommitTransactionAsync(cancellationToken);
                committedJourney = journey;
            } catch (DbUpdateConcurrencyException concurrencyException) {
                await SafeRollbackAsync(cancellationToken);
                throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, journeyId, concurrencyException);
            } catch (Exception) {
                await SafeRollbackAsync(cancellationToken);
                throw;
            }

            return await LoadDetailAfterCommitAsync(committedJourney, culture, cancellationToken);
        }

        public async Task DeleteAsync(
            long journeyId,
            string expectedRowVersion,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            m_journeyValidator.ValidateIdAndRowVersion(journeyId, expectedRowVersion, culture);
            RowVersionHelper.TryDecode(expectedRowVersion, out byte[] expectedBytes);

            try {
                await m_unitOfWork.BeginTransactionAsync(cancellationToken);

                Journey? journey = await m_journeyRepository.GetByIdWithDetailsAsync(
                    journeyId,
                    asNoTracking: false,
                    cancellationToken);

                if (journey == null) {
                    throw new JourneyNotFoundException(journeyId);
                }

                bool isRowVersionMatch = RowVersionHelper.AreEqual(journey.RowVersion, expectedBytes);
                if (!isRowVersionMatch) {
                    throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, journeyId);
                }

                bool isDeletableStatus = journey.Status == JourneyStatus.Planning;
                if (!isDeletableStatus) {
                    throw new JourneyDeletionNotAllowedException(journeyId, journey.Status);
                }

                m_journeyRepository.SetOriginalRowVersion(journey, expectedBytes);
                m_journeyRepository.Remove(journey);

                await m_unitOfWork.SaveChangesAsync(cancellationToken);
                await m_unitOfWork.CommitTransactionAsync(cancellationToken);
            } catch (DbUpdateConcurrencyException concurrencyException) {
                await SafeRollbackAsync(cancellationToken);
                throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, journeyId, concurrencyException);
            } catch (Exception) {
                await SafeRollbackAsync(cancellationToken);
                throw;
            }
        }

        public async Task BulkDeleteAsync(
            BulkDeleteJourneysRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            m_journeyValidator.ValidateBulkDelete(request, culture);
            List<DeleteJourneyItemDto> items = request.Items;

            Dictionary<long, byte[]> expectedVersionsById = new Dictionary<long, byte[]>();
            int itemIndex = 0;
            foreach (DeleteJourneyItemDto item in items) {
                RowVersionHelper.TryDecode(item.RowVersion, out byte[] decodedBytes);
                bool isAdded = expectedVersionsById.TryAdd(item.Id, decodedBytes);
                if (!isAdded) {
                    string duplicateMessage = m_localizer.GetText(LocalizationKeys.VALIDATION_DUPLICATE_ID, culture);
                    FieldError duplicateError = new FieldError($"items[{itemIndex}].id", duplicateMessage);
                    throw new BusinessValidationException(
                        LocalizationKeys.VALIDATION_DUPLICATE_ID,
                        duplicateMessage,
                        new FieldError[] { duplicateError });
                }

                itemIndex++;
            }

            try {
                await m_unitOfWork.BeginTransactionAsync(cancellationToken);

                IReadOnlyList<Journey> journeys = await m_journeyRepository.GetByIdsAsync(
                    expectedVersionsById.Keys.ToList(),
                    cancellationToken);

                Dictionary<long, Journey> journeysById = journeys.ToDictionary(journey => journey.Id);

                foreach (KeyValuePair<long, byte[]> entry in expectedVersionsById) {
                    bool exists = journeysById.TryGetValue(entry.Key, out Journey? journey);
                    if (!exists || journey == null) {
                        throw new JourneyNotFoundException(entry.Key);
                    }

                    bool isRowVersionMatch = RowVersionHelper.AreEqual(journey.RowVersion, entry.Value);
                    if (!isRowVersionMatch) {
                        throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, entry.Key);
                    }

                    bool isDeletable = journey.Status == JourneyStatus.Planning;
                    if (!isDeletable) {
                        throw new JourneyDeletionNotAllowedException(entry.Key, journey.Status);
                    }

                    m_journeyRepository.SetOriginalRowVersion(journey, entry.Value);
                }

                m_journeyRepository.RemoveRange(journeys);
                await m_unitOfWork.SaveChangesAsync(cancellationToken);
                await m_unitOfWork.CommitTransactionAsync(cancellationToken);
            } catch (DbUpdateConcurrencyException concurrencyException) {
                await SafeRollbackAsync(cancellationToken);
                long firstId = expectedVersionsById.Keys.First();
                throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, firstId, concurrencyException);
            } catch (Exception) {
                await SafeRollbackAsync(cancellationToken);
                throw;
            }
        }

        private static void SyncJourneyPlaces(Journey journey, List<long>? requestedPlaceIds) {
            HashSet<long> targetIds = new HashSet<long>(requestedPlaceIds ?? new List<long>());
            List<JourneyPlace> placesToRemove = journey.JourneyPlaces
                .Where(existing => !targetIds.Contains(existing.PlaceId))
                .ToList();

            foreach (JourneyPlace placeToRemove in placesToRemove) {
                journey.JourneyPlaces.Remove(placeToRemove);
            }

            HashSet<long> existingIds = new HashSet<long>(
                journey.JourneyPlaces.Select(existing => existing.PlaceId));

            foreach (long placeId in targetIds) {
                bool alreadyPresent = existingIds.Contains(placeId);
                if (!alreadyPresent) {
                    journey.JourneyPlaces.Add(new JourneyPlace {
                        Journey = journey,
                        PlaceId = placeId
                    });
                }
            }
        }

        private async Task<JourneyDetailDto> LoadDetailAfterCommitAsync(
            Journey committedJourney,
            CultureInfo culture,
            CancellationToken cancellationToken) {
            try {
                return await GetByIdAsync(committedJourney.Id, culture, cancellationToken);
            } catch (Exception reloadException) when (!IsCriticalException(reloadException)) {
                bool isWarningEnabled = m_logger.IsEnabled(LogLevel.Warning);
                if (isWarningEnabled) {
                    m_logger.LogWarning(
                        reloadException,
                        "Journey {JourneyId} was committed, but post-commit reload failed. Returning fallback detail.",
                        committedJourney.Id);
                }

                return BuildFallbackDetail(committedJourney, culture);
            }
        }

        private JourneyDetailDto BuildFallbackDetail(Journey journey, CultureInfo culture) {
            bool isFrench = m_localizer.IsFrench(culture);
            bool hasMatchingCountry = journey.Country != null && journey.Country.Id == journey.CountryId;
            bool hasMatchingCurrency = journey.Currency != null
                && journey.CurrencyId.HasValue
                && journey.Currency.Id == journey.CurrencyId.Value;

            List<PlaceDto> places = journey.JourneyPlaces
                .Where(journeyPlace => journeyPlace.Place != null)
                .Select(journeyPlace => new PlaceDto {
                    Id = journeyPlace.Place.Id,
                    CountryId = journeyPlace.Place.CountryId,
                    Name = isFrench ? journeyPlace.Place.NameFr : journeyPlace.Place.NameEn
                })
                .OrderBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            List<long> placeIds = journey.JourneyPlaces
                .Select(journeyPlace => journeyPlace.PlaceId)
                .Distinct()
                .OrderBy(placeId => placeId)
                .ToList();

            return new JourneyDetailDto {
                Id = journey.Id,
                RowVersion = RowVersionHelper.Encode(journey.RowVersion),
                Name = journey.Name,
                Description = journey.Description,
                CountryId = journey.CountryId,
                CountryName = hasMatchingCountry
                    ? (isFrench ? journey.Country!.NameFr : journey.Country!.NameEn)
                    : string.Empty,
                CountryFlagCode = hasMatchingCountry ? journey.Country!.FlagCode : string.Empty,
                PlaceIds = placeIds,
                Places = places,
                StartDate = journey.StartDate,
                EndDate = journey.EndDate,
                CurrencyId = journey.CurrencyId,
                CurrencyCode = hasMatchingCurrency ? journey.Currency!.Code : null,
                Amount = journey.Amount,
                DurationDay = journey.DurationDay,
                DurationNight = journey.DurationNight,
                Status = journey.Status.ToString(),
                StatusLabel = m_localizer.GetStatusLabel(journey.Status, culture)
            };
        }

        private static bool IsCriticalException(Exception exception) {
            return exception is OutOfMemoryException
                || exception is StackOverflowException;
        }

        private async Task SafeRollbackAsync(CancellationToken cancellationToken) {
            try {
                await m_unitOfWork.RollbackTransactionAsync(cancellationToken);
            } catch (Exception rollbackException) {
                m_logger.LogError(rollbackException, "Failed to rollback database transaction.");
            }
        }

        private JourneyListItemDto MapListItem(
            JourneyListProjection projection,
            bool isFrench,
            CultureInfo culture) {
            return new JourneyListItemDto {
                Id = projection.Id,
                RowVersion = RowVersionHelper.Encode(projection.RowVersion),
                Name = projection.Name,
                Description = projection.Description,
                CountryId = projection.CountryId,
                CountryName = isFrench ? projection.CountryNameFr : projection.CountryNameEn,
                CountryFlagCode = projection.CountryFlagCode,
                StartDate = projection.StartDate,
                EndDate = projection.EndDate,
                CurrencyId = projection.CurrencyId,
                CurrencyCode = projection.CurrencyCode,
                Amount = projection.Amount,
                Status = projection.Status.ToString(),
                StatusLabel = m_localizer.GetStatusLabel(projection.Status, culture)
            };
        }

        private JourneyDetailDto MapDetail(Journey journey, CultureInfo culture) {
            bool isFrench = m_localizer.IsFrench(culture);

            List<PlaceDto> places = journey.JourneyPlaces
                .Select(journeyPlace => new PlaceDto {
                    Id = journeyPlace.Place.Id,
                    CountryId = journeyPlace.Place.CountryId,
                    Name = isFrench ? journeyPlace.Place.NameFr : journeyPlace.Place.NameEn
                })
                .OrderBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            List<long> placeIds = places.Select(place => place.Id).ToList();

            return new JourneyDetailDto {
                Id = journey.Id,
                RowVersion = RowVersionHelper.Encode(journey.RowVersion),
                Name = journey.Name,
                Description = journey.Description,
                CountryId = journey.CountryId,
                CountryName = isFrench ? journey.Country.NameFr : journey.Country.NameEn,
                CountryFlagCode = journey.Country.FlagCode,
                PlaceIds = placeIds,
                Places = places,
                StartDate = journey.StartDate,
                EndDate = journey.EndDate,
                CurrencyId = journey.CurrencyId,
                CurrencyCode = journey.Currency?.Code,
                Amount = journey.Amount,
                DurationDay = journey.DurationDay,
                DurationNight = journey.DurationNight,
                Status = journey.Status.ToString(),
                StatusLabel = m_localizer.GetStatusLabel(journey.Status, culture)
            };
        }

        #endregion Methods
    }
}
