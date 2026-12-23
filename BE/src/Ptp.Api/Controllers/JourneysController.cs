using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ptp.Api.Models;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Interfaces;
using Ptp.Common.Constants;
using Ptp.Common.Interfaces;

namespace Ptp.Api.Controllers {
    [ApiController]
    [Route("api/journeys")]
    public sealed class JourneysController : ControllerBase {
        #region Fields

        private readonly IJourneyService m_journeyService;
        private readonly IMessageLocalizer m_localizer;

        #endregion Fields

        #region Constructors

        public JourneysController(IJourneyService journeyService, IMessageLocalizer localizer) {
            m_journeyService = journeyService;
            m_localizer = localizer;
        }

        #endregion Constructors

        #region Methods

        [HttpGet("{id:long}", Name = "GetJourneyById")]
        [ProducesResponseType(typeof(ApiResponse<JourneyDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<JourneyDetailDto>>> GetByIdAsync(
            long id,
            CancellationToken cancellationToken) {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            JourneyDetailDto result = await m_journeyService.GetByIdAsync(id, culture, cancellationToken);
            string message = m_localizer.GetText(LocalizationKeys.RESPONSE_JOURNEY_RETRIEVED, culture);

            return Ok(BuildSuccessEnvelope(StatusCodes.Status200OK, message, result));
        }

        [HttpPost]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(ApiResponse<JourneyDetailDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ApiResponse<JourneyDetailDto>>> CreateAsync(
            [FromBody] CreateJourneyRequestDto request,
            CancellationToken cancellationToken) {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            JourneyDetailDto created = await m_journeyService.CreateAsync(
                request,
                culture,
                cancellationToken);

            string message = m_localizer.GetText(LocalizationKeys.RESPONSE_JOURNEY_CREATED, culture);
            ApiResponse<JourneyDetailDto> envelope = BuildSuccessEnvelope(
                StatusCodes.Status201Created,
                message,
                created);
            return CreatedAtRoute("GetJourneyById", new { id = created.Id }, envelope);
        }

        [HttpPut("{id:long}")]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(ApiResponse<JourneyDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ApiResponse<JourneyDetailDto>>> UpdateAsync(
            long id,
            [FromBody] UpdateJourneyRequestDto request,
            CancellationToken cancellationToken) {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            JourneyDetailDto updated = await m_journeyService.UpdateAsync(
                id,
                request,
                culture,
                cancellationToken);

            string message = m_localizer.GetText(LocalizationKeys.RESPONSE_JOURNEY_UPDATED, culture);
            return Ok(BuildSuccessEnvelope(StatusCodes.Status200OK, message, updated));
        }

        private static ApiResponse<T> BuildSuccessEnvelope<T>(int statusCode, string message, T data) {
            return ApiResponse<T>.Ok(statusCode, message, data);
        }

        #endregion Methods
    }
}
