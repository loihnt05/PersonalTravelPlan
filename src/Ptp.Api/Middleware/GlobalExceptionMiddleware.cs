using System;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Ptp.Api.Models;
using Ptp.Common.Constants;
using Ptp.Common.Exceptions;
using Ptp.Common.Interfaces;

namespace Ptp.Api.Middleware {
    public sealed class GlobalExceptionMiddleware {
        #region Fields

        private static readonly JsonSerializerOptions s_jsonOptions = new JsonSerializerOptions {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly RequestDelegate m_next;
        private readonly IMessageLocalizer m_localizer;
        private readonly ILogger<GlobalExceptionMiddleware> m_logger;

        #endregion Fields

        #region Constructors

        public GlobalExceptionMiddleware(
            RequestDelegate next,
            IMessageLocalizer localizer,
            ILogger<GlobalExceptionMiddleware> logger) {
            m_next = next;
            m_localizer = localizer;
            m_logger = logger;
        }

        #endregion Constructors

        #region Methods

        public async Task InvokeAsync(HttpContext context) {
            try {
                await m_next(context);
            } catch (Exception exception) when (!IsCriticalException(exception)) {
                await HandleExceptionAsync(context, exception);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception) {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            string traceId = context.TraceIdentifier;

            HttpStatusCode statusCode;
            ApiResponse<object> responseEnvelope;

            if (exception is BusinessValidationException validationException) {
                statusCode = HttpStatusCode.BadRequest;
                responseEnvelope = ApiResponse<object>.Fail(
                    (int)statusCode,
                    validationException.ErrorCode,
                    validationException.Message,
                    validationException.FieldErrors,
                    traceId);
                LogBusinessWarning(validationException, traceId);
            } else if (exception is JourneyNotFoundException || exception is ImageNotFoundException) {
                BusinessException notFoundException = (BusinessException)exception;
                statusCode = HttpStatusCode.NotFound;
                responseEnvelope = CreateBusinessFailure(statusCode, notFoundException, culture, traceId);
                LogBusinessWarning(notFoundException, traceId);
            } else if (exception is ConcurrentUpdateException concurrentException) {
                statusCode = HttpStatusCode.Conflict;
                responseEnvelope = CreateBusinessFailure(statusCode, concurrentException, culture, traceId);
                LogBusinessWarning(concurrentException, traceId);
            } else if (exception is BusinessException businessException) {
                statusCode = HttpStatusCode.BadRequest;
                responseEnvelope = CreateBusinessFailure(statusCode, businessException, culture, traceId);
                LogBusinessWarning(businessException, traceId);
            } else {
                statusCode = HttpStatusCode.InternalServerError;
                string localizedMessage = m_localizer.GetText(LocalizationKeys.ERROR_UNEXPECTED, culture);
                responseEnvelope = ApiResponse<object>.Fail(
                    (int)statusCode,
                    ErrorCodes.UNEXPECTED_ERROR,
                    localizedMessage,
                    Array.Empty<FieldError>(),
                    traceId);

                bool isErrorLoggingEnabled = m_logger.IsEnabled(LogLevel.Error);
                if (isErrorLoggingEnabled) {
                    m_logger.LogError(
                        exception,
                        "Unhandled technical error occurred. TraceId={TraceId}, Path={Path}.",
                        traceId,
                        context.Request.Path);
                }
            }

            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/json; charset=utf-8";

            string payload = JsonSerializer.Serialize(responseEnvelope, s_jsonOptions);
            await context.Response.WriteAsync(payload);
        }

        private ApiResponse<object> CreateBusinessFailure(
            HttpStatusCode statusCode,
            BusinessException exception,
            CultureInfo culture,
            string traceId) {
            string localizedMessage = m_localizer.GetText(exception.MessageKey, culture, exception.MessageArgs);
            return ApiResponse<object>.Fail(
                (int)statusCode,
                exception.ErrorCode,
                localizedMessage,
                Array.Empty<FieldError>(),
                traceId);
        }

        private void LogBusinessWarning(BusinessException exception, string traceId) {
            bool isWarningEnabled = m_logger.IsEnabled(LogLevel.Warning);
            if (isWarningEnabled) {
                m_logger.LogWarning(
                    exception,
                    "Business error occurred. ErrorCode={ErrorCode}, TraceId={TraceId}.",
                    exception.ErrorCode,
                    traceId);
            }
        }

        private static bool IsCriticalException(Exception exception) {
            return exception is OutOfMemoryException
                || exception is StackOverflowException;
        }

        #endregion Methods
    }
}
