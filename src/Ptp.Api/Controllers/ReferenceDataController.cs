using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ptp.Api.Models;
using Ptp.Business.Dtos.Reference;
using Ptp.Business.Interfaces;
using Ptp.Common.Constants;
using Ptp.Common.Interfaces;

namespace Ptp.Api.Controllers {
    [Route("api")]
    public sealed class ReferenceDataController : BaseApiController {
        #region Fields

        private readonly IReferenceDataService m_referenceDataService;

        #endregion Fields

        #region Constructors

        public ReferenceDataController(
            IReferenceDataService referenceDataService,
            IMessageLocalizer localizer)
            : base(localizer) {
            m_referenceDataService = referenceDataService;
        }

        #endregion Constructors

        #region Methods

        [HttpGet("reference-data")]
        [ProducesResponseType(typeof(ApiResponse<ReferenceDataDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetReferenceDataAsync(CancellationToken cancellationToken) {
            ReferenceDataDto result = await m_referenceDataService.GetReferenceDataAsync(
                CurrentCulture,
                cancellationToken);
            return OkResponse(result, LocalizationKeys.RESPONSE_REFERENCE_DATA_RETRIEVED);
        }

        [HttpGet("countries/{countryId:long}/places")]
        [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PlaceDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPlacesByCountryAsync(
            long countryId,
            CancellationToken cancellationToken) {
            IReadOnlyList<PlaceDto> places = await m_referenceDataService.GetPlacesByCountryIdAsync(
                countryId,
                CurrentCulture,
                cancellationToken);

            string messageKey = places.Count == 0
                ? LocalizationKeys.RESPONSE_PLACES_EMPTY
                : LocalizationKeys.RESPONSE_PLACES_RETRIEVED;
            return OkResponse(places, messageKey);
        }

        #endregion Methods
    }
}
