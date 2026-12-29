using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ptp.Business.Dtos.Common;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Interfaces;
using Ptp.Business.Mapping;
using Ptp.Business.Options;
using Ptp.Business.Pagination;
using Ptp.Business.Queries;
using Ptp.Common.Enums;
using Ptp.Common.Exceptions;
using Ptp.Common.Interfaces;
using Ptp.Data.Entities;
using Ptp.Data.Interfaces;

namespace Ptp.Business.Services {
    public sealed class JourneyService : IJourneyService {
        #region Fields

        private const string JOURNEY_ENTITY_NAME = "Journey";

        private readonly IJourneyRepository m_journeyRepository;
        private readonly IUnitOfWork m_unitOfWork;
        private readonly IJourneyValidator m_journeyValidator;
        private readonly IMessageLocalizer m_localizer;
        private readonly IMapper m_mapper;
        private readonly SearchOptions m_searchOptions;

        #endregion Fields

        #region Constructors

        public JourneyService(
            IJourneyRepository journeyRepository,
            IUnitOfWork unitOfWork,
            IJourneyValidator journeyValidator,
            IMessageLocalizer localizer,
            IMapper mapper,
            IOptions<SearchOptions> searchOptions) {
            m_journeyRepository = journeyRepository;
            m_unitOfWork = unitOfWork;
            m_journeyValidator = journeyValidator;
            m_localizer = localizer;
            m_mapper = mapper;
            m_searchOptions = searchOptions.Value;
        }

        #endregion Constructors

        #region Methods

        public async Task<PagedResultDto<JourneyListItemDto>> SearchAsync(
            JourneySearchRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            m_journeyValidator.ValidateSearch(request, culture);

            IQueryable<Journey> filteredQuery = m_journeyRepository.GetQueryable().ApplyFilters(request);
            int totalCount = await m_journeyRepository.CountAsync(filteredQuery, cancellationToken);

            PaginationWindow pagination = PaginationWindow.Create(
                request.Page,
                request.PageSize,
                totalCount,
                m_searchOptions);
            if (!pagination.HasItems) {
                return pagination.ToEmptyResult<JourneyListItemDto>();
            }

            bool useFrenchNames = m_localizer.IsFrench(culture);
            IQueryable<Journey> pagedQuery = filteredQuery
                .ApplySorting(request, useFrenchNames)
                .Skip(pagination.SkipCount)
                .Take(pagination.TakeCount);

            IReadOnlyList<Journey> journeys = await m_journeyRepository.ToListAsync(pagedQuery, cancellationToken);
            List<JourneyListItemDto> mappedItems = m_mapper.MapWithLocalization<List<JourneyListItemDto>>(
                journeys,
                culture,
                m_localizer);

            return pagination.ToPagedResult(mappedItems);
        }

        public async Task<JourneyDetailDto> GetByIdAsync(
            long journeyId,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            Journey? journey = await m_journeyRepository.GetByIdWithDetailsAsync(journeyId, cancellationToken);

            if (journey == null) {
                throw new JourneyNotFoundException(journeyId);
            }

            return m_mapper.MapWithLocalization<JourneyDetailDto>(journey, culture, m_localizer);
        }

        public async Task<long> CreateAsync(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            await m_journeyValidator.ValidateCreateAsync(request, culture, cancellationToken);

            Journey journey = m_mapper.Map<Journey>(request);

            await m_journeyRepository.AddAsync(journey, cancellationToken);
            await m_unitOfWork.SaveChangesAsync(cancellationToken);

            return journey.Id;
        }

        public async Task UpdateAsync(
            long journeyId,
            UpdateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            await m_journeyValidator.ValidateUpdateAsync(journeyId, request, culture, cancellationToken);

            Journey? journey = await m_journeyRepository.GetByIdWithPlacesAsync(journeyId, cancellationToken);
            if (journey == null) {
                throw new JourneyNotFoundException(journeyId);
            }

            m_mapper.Map(request, journey);
            m_journeyRepository.Update(journey, request.RowVersion!);

            try {
                await m_unitOfWork.SaveChangesAsync(cancellationToken);
            } catch (DbUpdateConcurrencyException concurrencyException) {
                throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, journeyId, concurrencyException);
            }
        }

        public async Task<DeleteResultDto> DeleteAsync(
            long journeyId,
            byte[]? expectedRowVersion,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            m_journeyValidator.ValidateDelete(journeyId, expectedRowVersion, culture);

            Journey? journey = await m_journeyRepository.GetByIdAsync(journeyId, cancellationToken);
            if (journey == null) {
                throw new JourneyNotFoundException(journeyId);
            }

            EnsureDeletableStatus(journey);
            m_journeyRepository.Remove(journey, expectedRowVersion!);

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

            Dictionary<long, byte[]> expectedVersions = request.Items.ToDictionary(
                item => item.Id,
                item => item.RowVersion!);
            List<long> requestedIds = expectedVersions.Keys.ToList();

            IReadOnlyList<Journey> journeys = await m_journeyRepository.GetByIdsAsync(requestedIds, cancellationToken);
            ValidateBulkDeleteTargets(requestedIds, journeys);

            m_journeyRepository.RemoveRange(journeys, expectedVersions);

            try {
                await m_unitOfWork.SaveChangesAsync(cancellationToken);
            } catch (DbUpdateConcurrencyException concurrencyException) {
                long conflictedId = ResolveConflictedJourneyId(concurrencyException, requestedIds[0]);
                throw new ConcurrentUpdateException(JOURNEY_ENTITY_NAME, conflictedId, concurrencyException);
            }

            return new DeleteResultDto {
                DeletedIds = requestedIds,
                DeletedCount = requestedIds.Count
            };
        }

        private static void ValidateBulkDeleteTargets(IReadOnlyList<long> requestedIds, IReadOnlyList<Journey> journeys) {
            if (journeys.Count != requestedIds.Count) {
                HashSet<long> foundIds = journeys.Select(journey => journey.Id).ToHashSet();
                long missingId = requestedIds.First(id => !foundIds.Contains(id));
                throw new JourneyNotFoundException(missingId);
            }

            Journey? nonDeletable = journeys.FirstOrDefault(journey => journey.Status != JourneyStatus.Planning);
            if (nonDeletable != null) {
                throw new JourneyDeletionNotAllowedException(nonDeletable.Id, nonDeletable.Status);
            }
        }

        private static void EnsureDeletableStatus(Journey journey) {
            if (journey.Status != JourneyStatus.Planning) {
                throw new JourneyDeletionNotAllowedException(journey.Id, journey.Status);
            }
        }

        private static long ResolveConflictedJourneyId(
            DbUpdateConcurrencyException concurrencyException,
            long fallbackJourneyId) {
            long conflictedId = concurrencyException.Entries
                .Select(entry => entry.Entity)
                .OfType<Journey>()
                .Select(journey => journey.Id)
                .FirstOrDefault();

            return conflictedId > 0 ? conflictedId : fallbackJourneyId;
        }

        #endregion Methods
    }
}
