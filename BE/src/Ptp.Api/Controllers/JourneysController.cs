using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ptp.Api.Models;
using Ptp.Business.Dtos.Common;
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

        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<PagedResultDto<JourneyListItemDto>>), StatusCodes.Status200OK)]
        public async Task<ActionResult<ApiResponse<PagedResultDto<JourneyListItemDto>>>> SearchAsync(
            [FromQuery] JourneySearchRequestDto request,
            CancellationToken cancellationToken) {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            PagedResultDto<JourneyListItemDto> result = await m_journeyService.SearchAsync(
                request,
                culture,
                cancellationToken);

            string messageKey = result.Items.Count == 0
                ? LocalizationKeys.RESPONSE_JOURNEYS_EMPTY
                : LocalizationKeys.RESPONSE_JOURNEYS_RETRIEVED;
            string message = m_localizer.GetText(messageKey, culture);

            return Ok(BuildSuccessEnvelope(StatusCodes.Status200OK, message, result));
        }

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

        [HttpDelete("{id:long}")]
        [ProducesResponseType(typeof(ApiResponse<DeleteResultDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ApiResponse<DeleteResultDto>>> DeleteAsync(
            long id,
            [FromQuery] string? rowVersion,
            CancellationToken cancellationToken) {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            await m_journeyService.DeleteAsync(id, rowVersion ?? string.Empty, culture, cancellationToken);

            string message = m_localizer.GetText(LocalizationKeys.RESPONSE_JOURNEY_DELETED, culture);
            DeleteResultDto data = new DeleteResultDto {
                DeletedIds = new long[] { id },
                DeletedCount = 1
            };

            return Ok(BuildSuccessEnvelope(StatusCodes.Status200OK, message, data));
        }

        [HttpPost("bulk-delete")]
        [ProducesResponseType(typeof(ApiResponse<DeleteResultDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ApiResponse<DeleteResultDto>>> BulkDeleteAsync(
            [FromBody] BulkDeleteJourneysRequestDto request,
            CancellationToken cancellationToken) {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            await m_journeyService.BulkDeleteAsync(request, culture, cancellationToken);

            List<long> deletedIds = (request.Items ?? new List<DeleteJourneyItemDto>())
                .Select(item => item.Id)
                .Distinct()
                .ToList();
            string message = m_localizer.GetText(LocalizationKeys.RESPONSE_JOURNEYS_BULK_DELETED, culture);
            DeleteResultDto data = new DeleteResultDto {
                DeletedIds = deletedIds,
                DeletedCount = deletedIds.Count
            };

            return Ok(BuildSuccessEnvelope(StatusCodes.Status200OK, message, data));
        }

        private static ApiResponse<T> BuildSuccessEnvelope<T>(int statusCode, string message, T data) {
            return ApiResponse<T>.Ok(statusCode, message, data);
        }

        #endregion Methods
    }
}
