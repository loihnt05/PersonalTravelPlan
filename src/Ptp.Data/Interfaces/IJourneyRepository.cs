using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ptp.Data.Entities;

namespace Ptp.Data.Interfaces {
    public interface IJourneyRepository {
        #region Methods

        IQueryable<Journey> GetQueryable();

        Task<int> CountAsync(IQueryable<Journey> query, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Journey>> ToListAsync(IQueryable<Journey> query, CancellationToken cancellationToken = default);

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

        Task<JourneyImage?> GetImageByIdAsync(long imageId, CancellationToken cancellationToken = default);

        void RemoveImage(JourneyImage image);

        void Remove(Journey journey);

        void RemoveRange(IEnumerable<Journey> journeys);

        #endregion Methods
    }
}