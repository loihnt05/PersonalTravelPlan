using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using Ptp.Data.Context;
using Ptp.Data.Interfaces;

namespace Ptp.Data.Repositories {
    public sealed class UnitOfWork : IUnitOfWork {
        #region Fields

        private readonly PtpDbContext m_dbContext;
        private IDbContextTransaction? m_currentTransaction;

        #endregion Fields

        #region Constructors

        public UnitOfWork(PtpDbContext dbContext) {
            m_dbContext = dbContext;
        }

        #endregion Constructors

        #region Methods

        public async Task BeginTransactionAsync(CancellationToken cancellationToken = default) {
            if (m_currentTransaction != null) {
                return;
            }

            m_currentTransaction = await m_dbContext.Database.BeginTransactionAsync(cancellationToken);
        }

        public async Task CommitTransactionAsync(CancellationToken cancellationToken = default) {
            if (m_currentTransaction == null) {
                return;
            }

            try {
                await m_currentTransaction.CommitAsync(cancellationToken);
            } finally {
                await DisposeTransactionAsync();
            }
        }

        public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default) {
            if (m_currentTransaction == null) {
                return;
            }

            try {
                await m_currentTransaction.RollbackAsync(cancellationToken);
            } finally {
                await DisposeTransactionAsync();
            }
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) {
            return m_dbContext.SaveChangesAsync(cancellationToken);
        }

        public void Dispose() {
            if (m_currentTransaction != null) {
                m_currentTransaction.Dispose();
                m_currentTransaction = null;
            }
        }

        public async ValueTask DisposeAsync() {
            await DisposeTransactionAsync();
        }

        private async Task DisposeTransactionAsync() {
            if (m_currentTransaction != null) {
                await m_currentTransaction.DisposeAsync();
                m_currentTransaction = null;
            }
        }

        #endregion Methods
    }
}
