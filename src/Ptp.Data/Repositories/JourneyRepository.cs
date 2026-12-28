using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Ptp.Data.Context;
using Ptp.Data.Entities;
using Ptp.Data.Interfaces;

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

        public IQueryable<Journey> GetQueryable() {
            return m_dbContext.Journeys
                .AsNoTracking()
                .Include(journey => journey.Country)
                .Include(journey => journey.Currency);
        }

        public Task<int> CountAsync(IQueryable<Journey> query, CancellationToken cancellationToken = default) {
            return query.CountAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Journey>> ToListAsync(
            IQueryable<Journey> query,
            CancellationToken cancellationToken = default) {
            List<Journey> journeys = await query.ToListAsync(cancellationToken);
            return journeys;
        }

        public Task<Journey?> GetByIdAsync(long journeyId, CancellationToken cancellationToken = default) {
            return m_dbContext.Journeys
                .FirstOrDefaultAsync(journey => journey.Id == journeyId, cancellationToken);
        }

        public Task<Journey?> GetByIdWithPlacesAsync(long journeyId, CancellationToken cancellationToken = default) {
            return m_dbContext.Journeys
                .Include(journey => journey.JourneyPlaces)
                .FirstOrDefaultAsync(journey => journey.Id == journeyId, cancellationToken);
        }

        public Task<Journey?> GetByIdWithDetailsAsync(long journeyId, CancellationToken cancellationToken = default) {
            return m_dbContext.Journeys
                .AsNoTracking()
                .Include(journey => journey.Country)
                .Include(journey => journey.Currency)
                .Include(journey => journey.JourneyPlaces)
                    .ThenInclude(journeyPlace => journeyPlace.Place)
                .AsSplitQuery()
                .FirstOrDefaultAsync(journey => journey.Id == journeyId, cancellationToken);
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

        public void Update(Journey journey, byte[] expectedRowVersion) {
            m_dbContext.Entry(journey).Property(entity => entity.RowVersion).OriginalValue = expectedRowVersion;
        }

        public void Remove(Journey journey, byte[] expectedRowVersion) {
            m_dbContext.Entry(journey).Property(entity => entity.RowVersion).OriginalValue = expectedRowVersion;
            m_dbContext.Journeys.Remove(journey);
        }

        public void RemoveRange(IEnumerable<Journey> journeys, IReadOnlyDictionary<long, byte[]> expectedRowVersions) {
            foreach (Journey journey in journeys) {
                m_dbContext.Entry(journey).Property(entity => entity.RowVersion).OriginalValue =
                    expectedRowVersions[journey.Id];
            }

            m_dbContext.Journeys.RemoveRange(journeys);
        }

        #endregion Methods
    }
}