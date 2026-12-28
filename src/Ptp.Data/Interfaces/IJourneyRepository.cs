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

        Task<Journey?> GetByIdAsync(long journeyId, CancellationToken cancellationToken = default);

        Task<Journey?> GetByIdWithPlacesAsync(long journeyId, CancellationToken cancellationToken = default);

        Task<Journey?> GetByIdWithDetailsAsync(long journeyId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Journey>> GetByIdsAsync(
            IReadOnlyCollection<long> journeyIds,
            CancellationToken cancellationToken = default);

        Task AddAsync(Journey journey, CancellationToken cancellationToken = default);

        void Update(Journey journey, byte[] expectedRowVersion);

        void Remove(Journey journey, byte[] expectedRowVersion);

        void RemoveRange(IEnumerable<Journey> journeys, IReadOnlyDictionary<long, byte[]> expectedRowVersions);

        #endregion Methods
    }
}