using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ptp.Api.Helpers;
using Ptp.Api.Models;
using Ptp.Business.Dtos.Common;
using Ptp.Business.Dtos.Images;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Interfaces;
using Ptp.Common.Constants;
using Ptp.Common.Interfaces;

namespace Ptp.Api.Controllers {
    [Route("api/journeys")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public sealed class JourneysController : BaseApiController {
        #region Fields

        private const long MAX_MULTIPART_REQUEST_BYTES = 26214400;

        private readonly IJourneyService m_journeyService;
        private readonly IMultipartFormReader m_formReader;

        #endregion Fields

        #region Constructors

        public JourneysController(
            IJourneyService journeyService,
            IMultipartFormReader formReader,
            IMessageLocalizer localizer)
            : base(localizer) {
            m_journeyService = journeyService;
            m_formReader = formReader;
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
        public async Task<IActionResult> GetByIdAsync(long id, CancellationToken cancellationToken) {
            JourneyDetailDto result = await m_journeyService.GetByIdAsync(id, CurrentCulture, cancellationToken);
            return OkResponse(result, LocalizationKeys.RESPONSE_JOURNEY_RETRIEVED);
        }

        [HttpPost("form")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MAX_MULTIPART_REQUEST_BYTES)]
        [ProducesResponseType(typeof(ApiResponse<JourneyDetailDto>), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateWithImagesAsync(
            [FromForm] JourneyMultipartFormModel form,
            CancellationToken cancellationToken) {
            CreateJourneyRequestDto payload = m_formReader.ReadPayload<CreateJourneyRequestDto>(
                form?.Payload,
                CurrentCulture);
            IReadOnlyList<UploadedFileData> images = await m_formReader.ReadImagesAsync(
                form?.Images,
                CurrentCulture,
                cancellationToken);

            JourneyDetailDto created = await m_journeyService.CreateAsync(
                payload,
                images,
                CurrentCulture,
                cancellationToken);

            return CreatedResponse(
                "GetJourneyById",
                new { id = created.Id },
                created,
                LocalizationKeys.RESPONSE_JOURNEY_CREATED);
        }

        [HttpPut("{id:long}/form")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MAX_MULTIPART_REQUEST_BYTES)]
        [ProducesResponseType(typeof(ApiResponse<JourneyDetailDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateWithImagesAsync(
            long id,
            [FromForm] JourneyMultipartFormModel form,
            CancellationToken cancellationToken) {
            UpdateJourneyRequestDto payload = m_formReader.ReadPayload<UpdateJourneyRequestDto>(
                form?.Payload,
                CurrentCulture);
            IReadOnlyList<UploadedFileData> images = await m_formReader.ReadImagesAsync(
                form?.Images,
                CurrentCulture,
                cancellationToken);

            JourneyDetailDto updated = await m_journeyService.UpdateAsync(
                id,
                payload,
                images,
                CurrentCulture,
                cancellationToken);

            return OkResponse(updated, LocalizationKeys.RESPONSE_JOURNEY_UPDATED);
        }

        [HttpPost("{id:long}/images")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MAX_MULTIPART_REQUEST_BYTES)]
        [ProducesResponseType(typeof(ApiResponse<JourneyDetailDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UploadImagesAsync(
            long id,
            [FromQuery] string? rowVersion,
            [FromForm] List<IFormFile> images,
            CancellationToken cancellationToken) {
            IReadOnlyList<UploadedFileData> uploadedFiles = await m_formReader.ReadImagesAsync(
                images,
                CurrentCulture,
                cancellationToken);

            JourneyDetailDto updated = await m_journeyService.UploadImagesAsync(
                id,
                rowVersion ?? string.Empty,
                uploadedFiles,
                CurrentCulture,
                cancellationToken);

            return OkResponse(updated, LocalizationKeys.RESPONSE_IMAGES_UPLOADED);
        }

        [HttpDelete("{id:long}/images/{imageId:long}")]
        [ProducesResponseType(typeof(ApiResponse<JourneyDetailDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeleteImageAsync(
            long id,
            long imageId,
            [FromQuery] string? rowVersion,
            CancellationToken cancellationToken) {
            JourneyDetailDto updated = await m_journeyService.DeleteImageAsync(
                id,
                imageId,
                rowVersion ?? string.Empty,
                CurrentCulture,
                cancellationToken);

            return OkResponse(updated, LocalizationKeys.RESPONSE_IMAGE_DELETED);
        }

        [HttpGet("images/{imageId:long}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetImageAsync(long imageId, CancellationToken cancellationToken) {
            ImageFileResultDto result = await m_journeyService.GetImageContentAsync(imageId, cancellationToken);
            return File(result.Content, result.ContentType);
        }

        [HttpDelete("{id:long}")]
        [ProducesResponseType(typeof(ApiResponse<DeleteResultDto>), StatusCodes.Status200OK)]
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
