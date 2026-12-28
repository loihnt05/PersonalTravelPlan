using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ptp.Api.Models;
using Ptp.Business.Dtos.Common;
using Ptp.Common.Interfaces;

namespace Ptp.Api.Controllers {
    [ApiController]
    public abstract class BaseApiController : ControllerBase {
        #region Fields

        private readonly IMessageLocalizer m_localizer;

        #endregion Fields

        #region Constructors

        protected BaseApiController(IMessageLocalizer localizer) {
            m_localizer = localizer;
        }

        #endregion Constructors

        #region Properties

        protected CultureInfo CurrentCulture {
            get {
                return CultureInfo.CurrentUICulture;
            }
        }

        #endregion Properties

        #region Methods

        protected IActionResult OkResponse(string messageKey) {
            string message = m_localizer.GetText(messageKey, CurrentCulture);
            ApiResponse<object?> envelope = ApiResponse<object?>.Ok(StatusCodes.Status200OK, message, null);
            return Ok(envelope);
        }

        protected IActionResult OkResponse<T>(T data, string messageKey) {
            string message = m_localizer.GetText(messageKey, CurrentCulture);
            ApiResponse<T> envelope = ApiResponse<T>.Ok(StatusCodes.Status200OK, message, data);
            return Ok(envelope);
        }

        protected IActionResult CreatedResponse<T>(
            string routeName,
            object routeValues,
            T data,
            string messageKey) {
            string message = m_localizer.GetText(messageKey, CurrentCulture);
            ApiResponse<T> envelope = ApiResponse<T>.Ok(StatusCodes.Status201Created, message, data);
            return CreatedAtRoute(routeName, routeValues, envelope);
        }

        protected IActionResult PagedResponse<T>(PagedResultDto<T> pagedResult, string messageKey) {
            string message = m_localizer.GetText(messageKey, CurrentCulture);
            PagedApiResponse<T> envelope = PagedApiResponse<T>.FromPagedResult(
                StatusCodes.Status200OK,
                message,
                pagedResult);
            return Ok(envelope);
        }

        #endregion Methods
    }
}
