using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Ptp.Business.Dtos.Images;

namespace Ptp.Api.Helpers {
    public interface IMultipartFormReader {
        #region Methods

        T ReadPayload<T>(string? rawPayload, CultureInfo culture) where T : class;

        Task<IReadOnlyList<UploadedFileData>> ReadImagesAsync(
            List<IFormFile>? formFiles,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        #endregion Methods
    }
}
