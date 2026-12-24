using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Ptp.Business.Dtos.Images;
using Ptp.Business.Options;
using Ptp.Common.Constants;
using Ptp.Common.Exceptions;
using Ptp.Common.Interfaces;

namespace Ptp.Api.Helpers {
    public sealed class MultipartFormReader : IMultipartFormReader {
        #region Fields

        private const double BYTES_PER_MEGABYTE = 1048576.0;
        private const int READ_BUFFER_SIZE = 81920;
        private const string UNKNOWN_FILE_NAME = "unknown";

        private static readonly JsonSerializerOptions s_jsonOptions = CreateSerializerOptions();

        private readonly FileUploadOptions m_fileUploadOptions;
        private readonly IMessageLocalizer m_localizer;

        #endregion Fields

        #region Constructors

        public MultipartFormReader(
            IOptions<FileUploadOptions> fileUploadOptions,
            IMessageLocalizer localizer) {
            m_fileUploadOptions = fileUploadOptions.Value;
            m_localizer = localizer;
        }

        #endregion Constructors

        #region Methods

        public T ReadPayload<T>(string? rawPayload, CultureInfo culture) where T : class {
            bool hasPayload = !string.IsNullOrWhiteSpace(rawPayload);
            if (!hasPayload) {
                throw CreateInvalidPayloadException(culture);
            }

            try {
                T? deserialized = JsonSerializer.Deserialize<T>(rawPayload!, s_jsonOptions);
                if (deserialized == null) {
                    throw CreateInvalidPayloadException(culture);
                }

                return deserialized;
            } catch (JsonException) {
                throw CreateInvalidPayloadException(culture);
            }
        }

        public async Task<IReadOnlyList<UploadedFileData>> ReadImagesAsync(
            List<IFormFile>? formFiles,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            bool hasFiles = formFiles != null && formFiles.Count > 0;
            if (!hasFiles) {
                return Array.Empty<UploadedFileData>();
            }

            bool exceedsMaxFiles = formFiles!.Count > m_fileUploadOptions.MaxFilesPerRequest;
            if (exceedsMaxFiles) {
                string message = m_localizer.GetText(
                    LocalizationKeys.ERROR_TOO_MANY_FILES,
                    culture,
                    m_fileUploadOptions.MaxFilesPerRequest);
                throw new InvalidFileUploadException(
                    string.Empty,
                    LocalizationKeys.ERROR_TOO_MANY_FILES,
                    message,
                    m_fileUploadOptions.MaxFilesPerRequest);
            }

            List<UploadedFileData> result = new List<UploadedFileData>(formFiles.Count);
            foreach (IFormFile formFile in formFiles) {
                string fileName = string.IsNullOrWhiteSpace(formFile.FileName)
                    ? UNKNOWN_FILE_NAME
                    : formFile.FileName.Trim();
                bool exceedsDeclaredSize = formFile.Length > m_fileUploadOptions.MaxFileSizeBytes;
                if (exceedsDeclaredSize) {
                    ThrowFileSizeExceeded(fileName, culture);
                }

                byte[] bytes = await ReadBoundedBytesAsync(formFile, fileName, culture, cancellationToken);
                result.Add(new UploadedFileData {
                    OriginalFileName = fileName,
                    ContentType = formFile.ContentType ?? string.Empty,
                    Content = bytes
                });
            }

            return result;
        }

        private BusinessValidationException CreateInvalidPayloadException(CultureInfo culture) {
            string topMessage = m_localizer.GetText(LocalizationKeys.VALIDATION_REQUIRED_TOP, culture);
            string fieldMessage = m_localizer.GetText(LocalizationKeys.VALIDATION_DURATION_INVALID, culture);
            FieldError fieldError = new FieldError("payload", fieldMessage);
            return new BusinessValidationException(
                LocalizationKeys.VALIDATION_REQUIRED_TOP,
                topMessage,
                new FieldError[] { fieldError });
        }

        private async Task<byte[]> ReadBoundedBytesAsync(
            IFormFile formFile,
            string fileName,
            CultureInfo culture,
            CancellationToken cancellationToken) {
            long maxAllowed = m_fileUploadOptions.MaxFileSizeBytes;
            byte[] buffer = new byte[READ_BUFFER_SIZE];

            using (Stream inputStream = formFile.OpenReadStream())
            using (MemoryStream outputStream = new MemoryStream()) {
                long totalBytesRead = 0;
                int bytesRead = await inputStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                while (bytesRead > 0) {
                    totalBytesRead += bytesRead;
                    if (totalBytesRead > maxAllowed) {
                        ThrowFileSizeExceeded(fileName, culture);
                    }

                    outputStream.Write(buffer, 0, bytesRead);
                    bytesRead = await inputStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                }

                return outputStream.ToArray();
            }
        }

        private void ThrowFileSizeExceeded(string fileName, CultureInfo culture) {
            double megabytes = Math.Round(m_fileUploadOptions.MaxFileSizeBytes / BYTES_PER_MEGABYTE, 2);
            string formattedMb = megabytes.ToString("0.##", CultureInfo.InvariantCulture);
            string message = m_localizer.GetText(
                LocalizationKeys.ERROR_FILE_SIZE_EXCEEDED,
                culture,
                fileName,
                formattedMb);
            throw new InvalidFileUploadException(
                fileName,
                LocalizationKeys.ERROR_FILE_SIZE_EXCEEDED,
                message,
                fileName,
                formattedMb);
        }

        private static JsonSerializerOptions CreateSerializerOptions() {
            JsonSerializerOptions options = new JsonSerializerOptions {
                PropertyNameCaseInsensitive = true
            };
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }

        #endregion Methods
    }
}
