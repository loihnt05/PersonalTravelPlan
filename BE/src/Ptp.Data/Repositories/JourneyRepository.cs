using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Ptp.Common.Constants;
using Ptp.Common.Enums;
using Ptp.Data.Context;
using Ptp.Data.Entities;
using Ptp.Data.Interfaces;
using Ptp.Data.Models;

namespace Ptp.Data.Repositories {
    public sealed class JourneyRepository : IJourneyRepository {
        #region Fields

        private readonly PtpDbContext m_dbContext;

        #endregion Fields

        #region Constructors

        public JourneyRepository(PtpDbContext dbContext) {
            m_dbContext = dbContext;
        }

        #endregion Constructors

        #region Methods

        public async Task<PagedQueryResult<JourneyListProjection>> SearchAsync(
            JourneySearchFilter filter,
            CancellationToken cancellationToken = default) {
            IQueryable<Journey> query = ApplyFilters(m_dbContext.Journeys.AsNoTracking(), filter);
            int totalCount = await query.CountAsync(cancellationToken);

            bool isLimitReached = totalCount > filter.MaxRowsLimit;
            int effectiveTotalCount = isLimitReached ? filter.MaxRowsLimit : totalCount;

            int safePage = filter.Page > 0 ? filter.Page : 1;
            int safePageSize = filter.PageSize > 0 ? filter.PageSize : 0;
            if (safePageSize == 0 || effectiveTotalCount <= 0) {
                return new PagedQueryResult<JourneyListProjection>(
                    Array.Empty<JourneyListProjection>(),
                    totalCount,
                    effectiveTotalCount,
                    isLimitReached);
            }

            long skipCountLong = ((long)safePage - 1L) * safePageSize;
            if (skipCountLong >= effectiveTotalCount) {
                return new PagedQueryResult<JourneyListProjection>(
                    Array.Empty<JourneyListProjection>(),
                    totalCount,
                    effectiveTotalCount,
                    isLimitReached);
            }

            int skipCount = (int)skipCountLong;
            int remainingRows = effectiveTotalCount - skipCount;
            int takeCount = Math.Min(safePageSize, remainingRows);

            IQueryable<Journey> sortedQuery = ApplySorting(query, filter);
            List<JourneyListProjection> items = await sortedQuery
                .Skip(skipCount)
                .Take(takeCount)
                .Select(journey => new JourneyListProjection {
                    Id = journey.Id,
                    RowVersion = journey.RowVersion,
                    Name = journey.Name,
                    Description = journey.Description,
                    CountryId = journey.CountryId,
                    CountryNameEn = journey.Country.NameEn,
                    CountryNameFr = journey.Country.NameFr,
                    CountryFlagCode = journey.Country.FlagCode,
                    StartDate = journey.StartDate,
                    EndDate = journey.EndDate,
                    CurrencyId = journey.CurrencyId,
                    CurrencyCode = journey.Currency != null ? journey.Currency.Code : null,
                    Amount = journey.Amount,
                    Status = journey.Status
                })
                .ToListAsync(cancellationToken);

            return new PagedQueryResult<JourneyListProjection>(
                items,
                totalCount,
                effectiveTotalCount,
                isLimitReached);
        }

        public Task<Journey?> GetByIdWithDetailsAsync(
            long journeyId,
            bool asNoTracking,
            CancellationToken cancellationToken = default) {
            IQueryable<Journey> query = m_dbContext.Journeys
                .Include(journey => journey.Country)
                .Include(journey => journey.Currency)
                .Include(journey => journey.JourneyPlaces)
                    .ThenInclude(journeyPlace => journeyPlace.Place)
                .AsSplitQuery();

            if (asNoTracking) {
                query = query.AsNoTracking();
            }

            return query.FirstOrDefaultAsync(journey => journey.Id == journeyId, cancellationToken);
        }

        public async Task<IReadOnlyList<Journey>> GetByIdsAsync(
            IReadOnlyCollection<long> journeyIds,
            CancellationToken cancellationToken = default) {
            bool hasIds = journeyIds != null && journeyIds.Count > 0;
            if (!hasIds) {
                return Array.Empty<Journey>();
            }

            List<Journey> journeys = await m_dbContext.Journeys
                .Where(journey => journeyIds!.Contains(journey.Id))
                .ToListAsync(cancellationToken);

            return journeys;
        }

        public async Task AddAsync(Journey journey, CancellationToken cancellationToken = default) {
            await m_dbContext.Journeys.AddAsync(journey, cancellationToken);
        }

        public void SetOriginalRowVersion(Journey journey, byte[] expectedRowVersion) {
            m_dbContext.Entry(journey).Property(entity => entity.RowVersion).OriginalValue = expectedRowVersion;
        }

        public void MarkModified(Journey journey) {
            m_dbContext.Entry(journey).Property(entity => entity.Name).IsModified = true;
        }

        public void Remove(Journey journey) {
            m_dbContext.Journeys.Remove(journey);
        }

        public void RemoveRange(IEnumerable<Journey> journeys) {
            m_dbContext.Journeys.RemoveRange(journeys);
        }

        private static IQueryable<Journey> ApplyFilters(IQueryable<Journey> query, JourneySearchFilter filter) {
            bool hasKeyword = !string.IsNullOrWhiteSpace(filter.Keyword);
            if (hasKeyword) {
                string normalizedKeyword = filter.Keyword!.Trim().ToLower();
                query = query.Where(journey =>
                    journey.Name.ToLower().Contains(normalizedKeyword)
                    || journey.Description.ToLower().Contains(normalizedKeyword));
            }

            if (filter.Status.HasValue) {
                JourneyStatus targetStatus = filter.Status.Value;
                query = query.Where(journey => journey.Status == targetStatus);
            }

            if (filter.CountryId.HasValue) {
                long targetCountryId = filter.CountryId.Value;
                query = query.Where(journey => journey.CountryId == targetCountryId);
            }

            if (filter.CurrencyId.HasValue) {
                long targetCurrencyId = filter.CurrencyId.Value;
                query = query.Where(journey => journey.CurrencyId == targetCurrencyId);
            }

            if (filter.AmountFrom.HasValue) {
                decimal minAmount = filter.AmountFrom.Value;
                query = query.Where(journey => journey.Amount.HasValue && journey.Amount.Value >= minAmount);
            }

            if (filter.AmountTo.HasValue) {
                decimal maxAmount = filter.AmountTo.Value;
                query = query.Where(journey => journey.Amount.HasValue && journey.Amount.Value <= maxAmount);
            }

            if (filter.StartDateFrom.HasValue) {
                DateOnly startFrom = filter.StartDateFrom.Value;
                query = query.Where(journey => journey.StartDate >= startFrom);
            }

            if (filter.StartDateTo.HasValue) {
                DateOnly startTo = filter.StartDateTo.Value;
                query = query.Where(journey => journey.StartDate <= startTo);
            }

            if (filter.EndDateFrom.HasValue) {
                DateOnly endFrom = filter.EndDateFrom.Value;
                query = query.Where(journey => journey.EndDate.HasValue && journey.EndDate.Value >= endFrom);
            }

            if (filter.EndDateTo.HasValue) {
                DateOnly endTo = filter.EndDateTo.Value;
                query = query.Where(journey => journey.EndDate.HasValue && journey.EndDate.Value <= endTo);
            }

            return query;
        }

        private static IQueryable<Journey> ApplySorting(IQueryable<Journey> query, JourneySearchFilter filter) {
            string sortBy = (filter.SortBy ?? string.Empty).Trim();
            bool descending = filter.IsDescending;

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
                if (filter.UseFrenchNames) {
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
