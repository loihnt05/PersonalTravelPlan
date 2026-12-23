using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Ptp.Data.Entities;
using Ptp.Data.Models;

namespace Ptp.Data.Interfaces {
    public interface IJourneyRepository {
        #region Methods

        Task<PagedQueryResult<JourneyListProjection>> SearchAsync(
            JourneySearchFilter filter,
            CancellationToken cancellationToken = default);

        Task<Journey?> GetByIdWithDetailsAsync(
            long journeyId,
            bool asNoTracking,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Journey>> GetByIdsAsync(
            IReadOnlyCollection<long> journeyIds,
            CancellationToken cancellationToken = default);

        Task AddAsync(Journey journey, CancellationToken cancellationToken = default);

        void SetOriginalRowVersion(Journey journey, byte[] expectedRowVersion);

        void MarkModified(Journey journey);

        void Remove(Journey journey);

        void RemoveRange(IEnumerable<Journey> journeys);

        #endregion Methods
    }
}
