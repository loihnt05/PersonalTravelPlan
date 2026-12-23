using System.Collections.Generic;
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
    [Route("api/journeys")]
    public sealed class JourneysController : BaseApiController {
        #region Fields

        private readonly IJourneyService m_journeyService;

        #endregion Fields

        #region Constructors

        public JourneysController(IJourneyService journeyService, IMessageLocalizer localizer)
            : base(localizer) {
            m_journeyService = journeyService;
        }

        #endregion Constructors

        #region Methods

        [HttpGet]
        [ProducesResponseType(typeof(PagedApiResponse<JourneyListItemDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> SearchAsync(
            [FromQuery] JourneySearchRequestDto request,
            CancellationToken cancellationToken) {
            PagedResultDto<JourneyListItemDto> result = await m_journeyService.SearchAsync(
                request,
                CurrentCulture,
                cancellationToken);

            string messageKey = result.Items.Count == 0
                ? LocalizationKeys.RESPONSE_JOURNEYS_EMPTY
                : LocalizationKeys.RESPONSE_JOURNEYS_RETRIEVED;
            return PagedResponse(result, messageKey);
        }

        [HttpGet("{id:long}", Name = "GetJourneyById")]
        [ProducesResponseType(typeof(ApiResponse<JourneyDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetByIdAsync(long id, CancellationToken cancellationToken) {
            JourneyDetailDto result = await m_journeyService.GetByIdAsync(id, CurrentCulture, cancellationToken);
            return OkResponse(result, LocalizationKeys.RESPONSE_JOURNEY_RETRIEVED);
        }

        [HttpPost]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(ApiResponse<JourneyDetailDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateAsync(
            [FromBody] CreateJourneyRequestDto request,
            CancellationToken cancellationToken) {
            JourneyDetailDto created = await m_journeyService.CreateAsync(
                request,
                CurrentCulture,
                cancellationToken);

            return CreatedResponse(
                "GetJourneyById",
                new { id = created.Id },
                created,
                LocalizationKeys.RESPONSE_JOURNEY_CREATED);
        }

        [HttpPut("{id:long}")]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(ApiResponse<JourneyDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdateAsync(
            long id,
            [FromBody] UpdateJourneyRequestDto request,
            CancellationToken cancellationToken) {
            JourneyDetailDto updated = await m_journeyService.UpdateAsync(
                id,
                request,
                CurrentCulture,
                cancellationToken);

            return OkResponse(updated, LocalizationKeys.RESPONSE_JOURNEY_UPDATED);
        }

        [HttpDelete("{id:long}")]
        [ProducesResponseType(typeof(ApiResponse<DeleteResultDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DeleteAsync(
            long id,
            [FromQuery] string? rowVersion,
            CancellationToken cancellationToken) {
            await m_journeyService.DeleteAsync(id, rowVersion ?? string.Empty, CurrentCulture, cancellationToken);

            DeleteResultDto data = new DeleteResultDto {
                DeletedIds = new long[] { id },
                DeletedCount = 1
            };
            return OkResponse(data, LocalizationKeys.RESPONSE_JOURNEY_DELETED);
        }

        [HttpPost("bulk-delete")]
        [ProducesResponseType(typeof(ApiResponse<DeleteResultDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> BulkDeleteAsync(
            [FromBody] BulkDeleteJourneysRequestDto request,
            CancellationToken cancellationToken) {
            await m_journeyService.BulkDeleteAsync(request, CurrentCulture, cancellationToken);

            List<long> deletedIds = (request.Items ?? new List<DeleteJourneyItemDto>())
                .Select(item => item.Id)
                .Distinct()
                .ToList();
            DeleteResultDto data = new DeleteResultDto {
                DeletedIds = deletedIds,
                DeletedCount = deletedIds.Count
            };
            return OkResponse(data, LocalizationKeys.RESPONSE_JOURNEYS_BULK_DELETED);
        }

        #endregion Methods
    }
}
