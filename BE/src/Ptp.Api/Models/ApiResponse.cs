using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Ptp.Common.Exceptions;

namespace Ptp.Api.Models {
    public sealed class ApiResponse<T> {
        #region Properties

        public int Status {
            get;
            set;
        }

        public bool Success {
            get;
            set;
        }

        public string Message {
            get;
            set;
        } = string.Empty;

        public T? Data {
            get;
            set;
        }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ErrorCode {
            get;
            set;
        }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<FieldError>? FieldErrors {
            get;
            set;
        }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? TraceId {
            get;
            set;
        }

        #endregion Properties

        #region Methods

        public static ApiResponse<T> Ok(int status, string message, T data) {
            return new ApiResponse<T> {
                Status = status,
                Success = true,
                Message = message,
                Data = data,
                ErrorCode = null,
                FieldErrors = null,
                TraceId = null
            };
        }

        public static ApiResponse<T> Fail(
            int status,
            string errorCode,
            string message,
            IReadOnlyList<FieldError>? fieldErrors,
            string traceId) {
            return new ApiResponse<T> {
                Status = status,
                Success = false,
                Message = message,
                Data = default,
                ErrorCode = errorCode,
                FieldErrors = fieldErrors ?? Array.Empty<FieldError>(),
                TraceId = traceId
            };
        }

        #endregion Methods
    }
}
