using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Ptp.Business.Dtos.Journeys;

namespace Ptp.Business.Interfaces {
    public interface IJourneyValidator {
        #region Methods

        Task ValidateCreateAsync(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        Task ValidateUpdateAsync(
            long journeyId,
            UpdateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default);

        void ValidateSearch(JourneySearchRequestDto request, CultureInfo culture);

        void ValidateIdAndRowVersion(long journeyId, string? rowVersion, CultureInfo culture);

        void ValidateBulkDelete(BulkDeleteJourneysRequestDto request, CultureInfo culture);

        #endregion Methods
    }
}
