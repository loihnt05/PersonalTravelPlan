using System.Threading;
using System.Threading.Tasks;
using Ptp.Data.Entities;

namespace Ptp.Data.Interfaces {
    public interface IJourneyRepository {
        #region Methods

        Task<Journey?> GetByIdWithDetailsAsync(
            long journeyId,
            bool asNoTracking,
            CancellationToken cancellationToken = default);

        Task AddAsync(Journey journey, CancellationToken cancellationToken = default);

        void SetOriginalRowVersion(Journey journey, byte[] expectedRowVersion);

        void MarkModified(Journey journey);

        #endregion Methods
    }
}
