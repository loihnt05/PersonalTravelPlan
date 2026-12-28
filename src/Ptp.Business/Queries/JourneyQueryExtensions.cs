using System;
using System.Linq;
using System.Linq.Expressions;
using Ptp.Business.Dtos.Journeys;
using Ptp.Common.Constants;
using Ptp.Common.Enums;
using Ptp.Data.Entities;

namespace Ptp.Business.Queries {
    public static class JourneyQueryExtensions {
        #region Fields

        private const string DESCENDING_DIRECTION = "desc";

        #endregion Fields

        #region Methods

        public static IQueryable<Journey> ApplyFilters(
            this IQueryable<Journey> query,
            JourneySearchRequestDto request) {
            if (!string.IsNullOrWhiteSpace(request.Keyword)) {
                string normalizedKeyword = request.Keyword.Trim().ToLower();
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

        public static IQueryable<Journey> ApplySorting(
            this IQueryable<Journey> query,
            JourneySearchRequestDto request,
            bool useFrenchNames) {
            string sortBy = string.IsNullOrWhiteSpace(request.SortBy)
                ? JourneySortFields.START_DATE
                : request.SortBy.Trim();
            bool descending = DESCENDING_DIRECTION.Equals(request.SortDirection, StringComparison.OrdinalIgnoreCase);

            if (IsSortField(sortBy, JourneySortFields.NAME)) {
                return OrderByDirection(query, journey => journey.Name, descending);
            }

            if (IsSortField(sortBy, JourneySortFields.DESCRIPTION)) {
                return OrderByDirection(query, journey => journey.Description, descending);
            }

            if (IsSortField(sortBy, JourneySortFields.COUNTRY)) {
                return useFrenchNames
                    ? OrderByDirection(query, journey => journey.Country.NameFr, descending)
                    : OrderByDirection(query, journey => journey.Country.NameEn, descending);
            }

            if (IsSortField(sortBy, JourneySortFields.END_DATE)) {
                return OrderByDirection(query, journey => journey.EndDate, descending);
            }

            if (IsSortField(sortBy, JourneySortFields.CURRENCY)) {
                return OrderByDirection(
                    query,
                    journey => journey.Currency != null ? journey.Currency.Code : null,
                    descending);
            }

            if (IsSortField(sortBy, JourneySortFields.AMOUNT)) {
                return OrderByDirection(query, journey => journey.Amount, descending);
            }

            if (IsSortField(sortBy, JourneySortFields.STATUS)) {
                return OrderByDirection(query, journey => journey.Status, descending);
            }

            return OrderByDirection(query, journey => journey.StartDate, descending);
        }

        private static bool IsSortField(string sortBy, string targetField) {
            return targetField.Equals(sortBy, StringComparison.OrdinalIgnoreCase);
        }

        private static IQueryable<Journey> OrderByDirection<TKey>(
            IQueryable<Journey> query,
            Expression<Func<Journey, TKey>> keySelector,
            bool descending) {
            return descending
                ? query.OrderByDescending(keySelector).ThenBy(journey => journey.Id)
                : query.OrderBy(keySelector).ThenBy(journey => journey.Id);
        }

        #endregion Methods
    }
}
