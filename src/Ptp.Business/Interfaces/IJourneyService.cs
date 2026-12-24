using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Ptp.Business.Dtos.Common;
using Ptp.Business.Dtos.Images;
using Ptp.Business.Dtos.Journeys;

namespace Ptp.Business.Interfaces {
    public interface IJourneyService {
        #region Methods

        Task<PagedResultDto<JourneyListItemDto>> SearchAsync(
            JourneySearchRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<JourneyDetailDto> GetByIdAsync(
            long journeyId,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<JourneyDetailDto> CreateAsync(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<JourneyDetailDto> CreateAsync(
            CreateJourneyRequestDto request,
            IReadOnlyList<UploadedFileData> images,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<JourneyDetailDto> UpdateAsync(
            long journeyId,
            UpdateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<JourneyDetailDto> UpdateAsync(
            long journeyId,
            UpdateJourneyRequestDto request,
            IReadOnlyList<UploadedFileData> images,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(
            long journeyId,
            string expectedRowVersion,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task BulkDeleteAsync(
            BulkDeleteJourneysRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<JourneyDetailDto> UploadImagesAsync(
            long journeyId,
            string expectedRowVersion,
            IReadOnlyList<UploadedFileData> images,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<JourneyDetailDto> DeleteImageAsync(
            long journeyId,
            long imageId,
            string expectedRowVersion,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<ImageFileResultDto> GetImageContentAsync(
            long imageId,
            CancellationToken cancellationToken = default);

        #endregion Methods
    }
}
