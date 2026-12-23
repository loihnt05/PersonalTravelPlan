using System;
using System.Threading;
using System.Threading.Tasks;

namespace Ptp.Data.Interfaces {
    public interface IUnitOfWork : IAsyncDisposable, IDisposable {
        #region Methods

        Task BeginTransactionAsync(CancellationToken cancellationToken = default);

        Task CommitTransactionAsync(CancellationToken cancellationToken = default);

        Task RollbackTransactionAsync(CancellationToken cancellationToken = default);

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        #endregion Methods
    }
}
