using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Ptp.Business.Dtos.Common;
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

        Task<long> CreateAsync(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task UpdateAsync(
            long journeyId,
            UpdateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<DeleteResultDto> DeleteAsync(
            long journeyId,
            byte[]? expectedRowVersion,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task<DeleteResultDto> BulkDeleteAsync(
            BulkDeleteJourneysRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        #endregion Methods
    }
}
