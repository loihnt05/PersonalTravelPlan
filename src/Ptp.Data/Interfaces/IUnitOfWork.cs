using System.Threading;
using System.Threading.Tasks;

namespace Ptp.Data.Interfaces {
    public interface IUnitOfWork {
        #region Methods

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        #endregion Methods
    }
}