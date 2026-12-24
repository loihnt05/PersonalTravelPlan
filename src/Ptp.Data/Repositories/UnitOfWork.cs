using System.Threading;
using System.Threading.Tasks;
using Ptp.Data.Context;
using Ptp.Data.Interfaces;

namespace Ptp.Data.Repositories {
    public sealed class UnitOfWork : IUnitOfWork {
        #region Fields

        private readonly PtpDbContext m_dbContext;

        #endregion Fields

        #region Constructors

        public UnitOfWork(PtpDbContext dbContext) {
            m_dbContext = dbContext;
        }

        #endregion Constructors

        #region Methods

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) {
            return m_dbContext.SaveChangesAsync(cancellationToken);
        }

        #endregion Methods
    }
}