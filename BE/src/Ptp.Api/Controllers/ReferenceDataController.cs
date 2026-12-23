using System.Collections.Generic;
using System.Globalization;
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
    [ApiController]
    [Route("api")]
    public sealed class ReferenceDataController : ControllerBase {
        #region Fields

        private readonly IReferenceDataService m_referenceDataService;
        private readonly IMessageLocalizer m_localizer;

        #endregion Fields

        #region Constructors

        public ReferenceDataController(IReferenceDataService referenceDataService, IMessageLocalizer localizer) {
            m_referenceDataService = referenceDataService;
            m_localizer = localizer;
        }

        #endregion Constructors

        #region Methods

        [HttpGet("reference-data")]
        [ProducesResponseType(typeof(ApiResponse<ReferenceDataDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<ApiResponse<ReferenceDataDto>>> GetReferenceDataAsync(
            CancellationToken cancellationToken) {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            ReferenceDataDto result = await m_referenceDataService.GetReferenceDataAsync(culture, cancellationToken);
            string message = m_localizer.GetText(LocalizationKeys.RESPONSE_REFERENCE_DATA_RETRIEVED, culture);

            ApiResponse<ReferenceDataDto> envelope = ApiResponse<ReferenceDataDto>.Ok(
                StatusCodes.Status200OK,
                message,
                result);
            return Ok(envelope);
        }

        [HttpGet("countries/{countryId:long}/places")]
        [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PlaceDto>>), StatusCodes.Status200OK)]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<PlaceDto>>>> GetPlacesByCountryAsync(
            long countryId,
            CancellationToken cancellationToken) {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            IReadOnlyList<PlaceDto> places = await m_referenceDataService.GetPlacesByCountryIdAsync(
                countryId,
                culture,
                cancellationToken);

            string messageKey = places.Count == 0
                ? LocalizationKeys.RESPONSE_PLACES_EMPTY
                : LocalizationKeys.RESPONSE_PLACES_RETRIEVED;
            string message = m_localizer.GetText(messageKey, culture);

            ApiResponse<IReadOnlyList<PlaceDto>> envelope = ApiResponse<IReadOnlyList<PlaceDto>>.Ok(
                StatusCodes.Status200OK,
                message,
                places);
            return Ok(envelope);
        }

        #endregion Methods
    }
}
