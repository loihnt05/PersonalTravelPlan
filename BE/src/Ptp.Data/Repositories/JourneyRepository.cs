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

        public async Task AddAsync(Journey journey, CancellationToken cancellationToken = default) {
            await m_dbContext.Journeys.AddAsync(journey, cancellationToken);
        }

        public void SetOriginalRowVersion(Journey journey, byte[] expectedRowVersion) {
            m_dbContext.Entry(journey).Property(entity => entity.RowVersion).OriginalValue = expectedRowVersion;
        }

        public void MarkModified(Journey journey) {
            m_dbContext.Entry(journey).Property(entity => entity.Name).IsModified = true;
        }

        #endregion Methods
    }
}
