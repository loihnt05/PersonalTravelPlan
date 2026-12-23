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

        #endregion Methods
    }
}
