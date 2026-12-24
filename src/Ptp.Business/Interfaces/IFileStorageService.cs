using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Ptp.Business.Interfaces {
    public interface IFileStorageService {
        #region Methods

        Task<string> SaveAsync(string originalFileName, byte[] content, CancellationToken cancellationToken = default);

        Stream? OpenRead(string storedFileName);

        void DeleteIfExists(string storedFileName);

        #endregion Methods
    }
}
