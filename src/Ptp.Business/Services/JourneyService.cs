using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ptp.Business.Dtos.Common;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Interfaces;
using Ptp.Business.Mapping;
using Ptp.Business.Options;
using Ptp.Common.Constants;
using Ptp.Common.Enums;
using Ptp.Common.Exceptions;
using Ptp.Common.Helpers;
using Ptp.Common.Interfaces;
using Ptp.Data.Entities;
using Ptp.Data.Interfaces;

namespace Ptp.Business.Services {
    public sealed class JourneyService : IJourneyService {
        #region Fields

        private const string JOURNEY_ENTITY_NAME = "Journey";
        private const string DESCENDING_DIRECTION = "desc";

        private readonly IJourneyRepository m_journeyRepository;
        private readonly IUnitOfWork m_unitOfWork;
        private readonly IJourneyValidator m_journeyValidator;
        private readonly IMessageLocalizer m_localizer;
        private readonly IMapper m_mapper;
        private readonly SearchOptions m_searchOptions;
        private readonly ILogger<JourneyService> m_logger;

        #endregion Fields

        #region Constructors

        public JourneyService(
            IJourneyRepository journeyRepository,
            IUnitOfWork unitOfWork,
            IJourneyValidator journeyValidator,
            IMessageLocalizer localizer,
            IMapper mapper,
            IOptions<SearchOptions> searchOptions,
            ILogger<JourneyService> logger) {
            m_journeyRepository = journeyRepository;
            m_unitOfWork = unitOfWork;
            m_journeyValidator = journeyValidator;
            m_localizer = localizer;
            m_mapper = mapper;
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
            bool useFrenchNames = m_localizer.IsFrench(culture);

            IQueryable<Journey> filteredQuery = ApplyFilters(m_journeyRepository.GetQueryable(), request);
            int totalCount = await m_journeyRepository.CountAsync(filteredQuery, cancellationToken);

            bool isLimitReached = totalCount > m_searchOptions.MaxSearchRows;
            int effectiveTotalCount = isLimitReached ? m_searchOptions.MaxSearchRows : totalCount;
            int totalPages = effectiveTotalCount == 0
                ? 0
                : (int)Math.Ceiling(effectiveTotalCount / (double)pageSize);

            long skipCountLong = ((long)page - 1L) * pageSize;
            if (effectiveTotalCount <= 0 || skipCountLong >= effectiveTotalCount) {
                return new PagedResultDto<JourneyListItemDto> {
                    Items = Array.Empty<JourneyListItemDto>(),
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = totalCount,
                    EffectiveTotalCount = effectiveTotalCount,
                    TotalPages = totalPages,
                    IsLimitReached = isLimitReached
                };
            }

            int skipCount = (int)skipCountLong;
            int remainingRows = effectiveTotalCount - skipCount;
            int takeCount = Math.Min(pageSize, remainingRows);

            IQueryable<Journey> pagedQuery = ApplySorting(filteredQuery, request, useFrenchNames)
                .Skip(skipCount)
                .Take(takeCount);

            IReadOnlyList<Journey> journeys = await m_journeyRepository.ToListAsync(pagedQuery, cancellationToken);
            List<JourneyListItemDto> mappedItems = m_mapper.MapWithLocalization<List<JourneyListItemDto>>(
                journeys,
                culture,
                m_localizer);

            return new PagedResultDto<JourneyListItemDto> {
                Items = mappedItems,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                EffectiveTotalCount = effectiveTotalCount,
                TotalPages = totalPages,
                IsLimitReached = isLimitReached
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

            return m_mapper.MapWithLocalization<JourneyDetailDto>(journey, culture, m_localizer);
        }

        public async Task<JourneyDetailDto> CreateAsync(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            await m_journeyValidator.ValidateCreateAsync(request, culture, cancellationToken);

            Journey journey = m_mapper.Map<Journey>(request);
            SyncJourneyPlaces(journey, request.PlaceIds);

            await m_journeyRepository.AddAsync(journey, cancellationToken);
            await m_unitOfWork.SaveChangesAsync(cancellationToken);

            return await LoadDetailAfterCommitAsync(journey, culture, cancellationToken);
        }

        public async Task<JourneyDetailDto> UpdateAsync(
            long journeyId,
            UpdateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            await m_journeyValidator.ValidateUpdateAsync(journeyId, request, culture, cancellationToken);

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
            m_mapper.Map(request, journey);
            m_journeyRepository.MarkModified(journey);
            SyncJourneyPlaces(journey, request.PlaceIds);

            try {
                await m_unitOfWork.SaveChangesAsync(cancellationToken);
            } catch (DbUpdateConcurrencyException concurrencyException) {
                throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, journeyId, concurrencyException);
            }

            return await LoadDetailAfterCommitAsync(journey, culture, cancellationToken);
        }

        public async Task<DeleteResultDto> DeleteAsync(
            long journeyId,
            string expectedRowVersion,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            m_journeyValidator.ValidateIdAndRowVersion(journeyId, expectedRowVersion, culture);
            RowVersionHelper.TryDecode(expectedRowVersion, out byte[] expectedBytes);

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

            try {
                await m_unitOfWork.SaveChangesAsync(cancellationToken);
            } catch (DbUpdateConcurrencyException concurrencyException) {
                throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, journeyId, concurrencyException);
            }

            return new DeleteResultDto {
                DeletedIds = new long[] { journeyId },
                DeletedCount = 1
            };
        }

        public async Task<DeleteResultDto> BulkDeleteAsync(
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

            try {
                await m_unitOfWork.SaveChangesAsync(cancellationToken);
            } catch (DbUpdateConcurrencyException concurrencyException) {
                long firstId = expectedVersionsById.Keys.First();
                throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, firstId, concurrencyException);
            }

            List<long> deletedIds = expectedVersionsById.Keys.ToList();
            return new DeleteResultDto {
                DeletedIds = deletedIds,
                DeletedCount = deletedIds.Count
            };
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

                return m_mapper.MapWithLocalization<JourneyDetailDto>(committedJourney, culture, m_localizer);
            }
        }

        private static bool IsCriticalException(Exception exception) {
            return exception is OutOfMemoryException
                || exception is StackOverflowException;
        }

        private static IQueryable<Journey> ApplyFilters(IQueryable<Journey> query, JourneySearchRequestDto request) {
            bool hasKeyword = !string.IsNullOrWhiteSpace(request.Keyword);
            if (hasKeyword) {
                string normalizedKeyword = request.Keyword!.Trim().ToLower();
                query = query.Where(journey =>
                    journey.Name.ToLower().Contains(normalizedKeyword)
                    || journey.Description.ToLower().Contains(normalizedKeyword));
            }

            if (request.Status.HasValue) {
                JourneyStatus targetStatus = request.Status.Value;
                query = query.Where(journey => journey.Status == targetStatus);
            }

            if (request.CountryId.HasValue) {
                long targetCountryId = request.CountryId.Value;
                query = query.Where(journey => journey.CountryId == targetCountryId);
            }

            if (request.CurrencyId.HasValue) {
                long targetCurrencyId = request.CurrencyId.Value;
                query = query.Where(journey => journey.CurrencyId == targetCurrencyId);
            }

            if (request.AmountFrom.HasValue) {
                decimal minAmount = request.AmountFrom.Value;
                query = query.Where(journey => journey.Amount.HasValue && journey.Amount.Value >= minAmount);
            }

            if (request.AmountTo.HasValue) {
                decimal maxAmount = request.AmountTo.Value;
                query = query.Where(journey => journey.Amount.HasValue && journey.Amount.Value <= maxAmount);
            }

            if (request.StartDateFrom.HasValue) {
                DateOnly startFrom = request.StartDateFrom.Value;
                query = query.Where(journey => journey.StartDate >= startFrom);
            }

            if (request.StartDateTo.HasValue) {
                DateOnly startTo = request.StartDateTo.Value;
                query = query.Where(journey => journey.StartDate <= startTo);
            }

            if (request.EndDateFrom.HasValue) {
                DateOnly endFrom = request.EndDateFrom.Value;
                query = query.Where(journey => journey.EndDate.HasValue && journey.EndDate.Value >= endFrom);
            }

            if (request.EndDateTo.HasValue) {
                DateOnly endTo = request.EndDateTo.Value;
                query = query.Where(journey => journey.EndDate.HasValue && journey.EndDate.Value <= endTo);
            }

            return query;
        }

        private static IQueryable<Journey> ApplySorting(
            IQueryable<Journey> query,
            JourneySearchRequestDto request,
            bool useFrenchNames) {
            string sortBy = string.IsNullOrWhiteSpace(request.SortBy)
                ? JourneySortFields.START_DATE
                : request.SortBy.Trim();
            bool descending = DESCENDING_DIRECTION.Equals(request.SortDirection, StringComparison.OrdinalIgnoreCase);

            bool isNameSort = JourneySortFields.NAME.Equals(sortBy, StringComparison.OrdinalIgnoreCase);
            if (isNameSort) {
                return descending
                    ? query.OrderByDescending(journey => journey.Name).ThenBy(journey => journey.Id)
                    : query.OrderBy(journey => journey.Name).ThenBy(journey => journey.Id);
            }

            bool isDescriptionSort = JourneySortFields.DESCRIPTION.Equals(sortBy, StringComparison.OrdinalIgnoreCase);
            if (isDescriptionSort) {
                return descending
                    ? query.OrderByDescending(journey => journey.Description).ThenBy(journey => journey.Id)
                    : query.OrderBy(journey => journey.Description).ThenBy(journey => journey.Id);
            }

            bool isCountrySort = JourneySortFields.COUNTRY.Equals(sortBy, StringComparison.OrdinalIgnoreCase);
            if (isCountrySort) {
                if (useFrenchNames) {
                    return descending
                        ? query.OrderByDescending(journey => journey.Country.NameFr).ThenBy(journey => journey.Id)
                        : query.OrderBy(journey => journey.Country.NameFr).ThenBy(journey => journey.Id);
                }

                return descending
                    ? query.OrderByDescending(journey => journey.Country.NameEn).ThenBy(journey => journey.Id)
                    : query.OrderBy(journey => journey.Country.NameEn).ThenBy(journey => journey.Id);
            }

            bool isEndDateSort = JourneySortFields.END_DATE.Equals(sortBy, StringComparison.OrdinalIgnoreCase);
            if (isEndDateSort) {
                return descending
                    ? query.OrderByDescending(journey => journey.EndDate).ThenBy(journey => journey.Id)
                    : query.OrderBy(journey => journey.EndDate).ThenBy(journey => journey.Id);
            }

            bool isCurrencySort = JourneySortFields.CURRENCY.Equals(sortBy, StringComparison.OrdinalIgnoreCase);
            if (isCurrencySort) {
                return descending
                    ? query.OrderByDescending(journey => journey.Currency != null ? journey.Currency.Code : null)
                        .ThenBy(journey => journey.Id)
                    : query.OrderBy(journey => journey.Currency != null ? journey.Currency.Code : null)
                        .ThenBy(journey => journey.Id);
            }

            bool isAmountSort = JourneySortFields.AMOUNT.Equals(sortBy, StringComparison.OrdinalIgnoreCase);
            if (isAmountSort) {
                return descending
                    ? query.OrderByDescending(journey => journey.Amount).ThenBy(journey => journey.Id)
                    : query.OrderBy(journey => journey.Amount).ThenBy(journey => journey.Id);
            }

            bool isStatusSort = JourneySortFields.STATUS.Equals(sortBy, StringComparison.OrdinalIgnoreCase);
            if (isStatusSort) {
                return descending
                    ? query.OrderByDescending(journey => journey.Status).ThenBy(journey => journey.Id)
                    : query.OrderBy(journey => journey.Status).ThenBy(journey => journey.Id);
            }

            return descending
                ? query.OrderByDescending(journey => journey.StartDate).ThenBy(journey => journey.Id)
                : query.OrderBy(journey => journey.StartDate).ThenBy(journey => journey.Id);
        }

        #endregion Methods
    }
}
