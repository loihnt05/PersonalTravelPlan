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
                .Include(journey => journey.Currency)
                .Include(journey => journey.Images
                    .OrderBy(image => image.DisplayOrder)
                    .ThenBy(image => image.Id)
                    .Take(1));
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

        public Task<Journey?> GetByIdWithDetailsAsync(
            long journeyId,
            bool asNoTracking,
            CancellationToken cancellationToken = default) {
            IQueryable<Journey> query = m_dbContext.Journeys
                .Include(journey => journey.Country)
                .Include(journey => journey.Currency)
                .Include(journey => journey.JourneyPlaces)
                    .ThenInclude(journeyPlace => journeyPlace.Place)
                .Include(journey => journey.Images)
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
                .Include(journey => journey.Images)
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

        public Task<JourneyImage?> GetImageByIdAsync(long imageId, CancellationToken cancellationToken = default) {
            return m_dbContext.JourneyImages
                .AsNoTracking()
                .FirstOrDefaultAsync(image => image.Id == imageId, cancellationToken);
        }

        public void RemoveImage(JourneyImage image) {
            m_dbContext.JourneyImages.Remove(image);
        }

        public void Remove(Journey journey) {
            m_dbContext.Journeys.Remove(journey);
        }

        public void RemoveRange(IEnumerable<Journey> journeys) {
            m_dbContext.Journeys.RemoveRange(journeys);
        }

        #endregion Methods
    }
}