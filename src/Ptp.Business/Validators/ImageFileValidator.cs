using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Options;
using Ptp.Business.Dtos.Images;
using Ptp.Business.Interfaces;
using Ptp.Business.Options;
using Ptp.Common.Constants;
using Ptp.Common.Exceptions;
using Ptp.Common.Interfaces;

namespace Ptp.Business.Validators {
    public sealed class ImageFileValidator : IImageFileValidator {
        #region Fields

        private const double BYTES_PER_MEGABYTE = 1048576.0;
        private const string UNKNOWN_FILE_NAME = "unknown";

        private static readonly byte[] s_jpegSignature = new byte[] { 0xFF, 0xD8, 0xFF };
        private static readonly byte[] s_pngSignature = new byte[] {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A
        };
        private static readonly byte[] s_gif87aSignature = new byte[] { 0x47, 0x49, 0x46, 0x38, 0x37, 0x61 };
        private static readonly byte[] s_gif89aSignature = new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 };
        private static readonly byte[] s_webpRiffSignature = new byte[] { 0x52, 0x49, 0x46, 0x46 };
        private static readonly byte[] s_webpFourCcSignature = new byte[] { 0x57, 0x45, 0x42, 0x50 };

        private static readonly Dictionary<string, string[]> s_allowedMimeByExtension =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) {
                { ".jpg", new string[] { "image/jpeg", "image/pjpeg" } },
                { ".jpeg", new string[] { "image/jpeg", "image/pjpeg" } },
                { ".png", new string[] { "image/png" } },
                { ".gif", new string[] { "image/gif" } },
                { ".webp", new string[] { "image/webp" } }
            };

        private readonly FileUploadOptions m_options;
        private readonly IMessageLocalizer m_localizer;

        #endregion Fields

        #region Constructors

        public ImageFileValidator(IOptions<FileUploadOptions> options, IMessageLocalizer localizer) {
            m_options = options.Value;
            m_localizer = localizer;
        }

        #endregion Constructors

        #region Methods

        public void ValidateBatch(IReadOnlyList<UploadedFileData> files, CultureInfo culture) {
            bool hasFiles = files != null && files.Count > 0;
            if (!hasFiles) {
                return;
            }

            bool exceedsMaxFiles = files!.Count > m_options.MaxFilesPerRequest;
            if (exceedsMaxFiles) {
                string message = m_localizer.GetText(
                    LocalizationKeys.ERROR_TOO_MANY_FILES,
                    culture,
                    m_options.MaxFilesPerRequest);
                throw new InvalidFileUploadException(
                    string.Empty,
                    LocalizationKeys.ERROR_TOO_MANY_FILES,
                    message,
                    m_options.MaxFilesPerRequest);
            }

            foreach (UploadedFileData file in files) {
                Validate(file, culture);
            }
        }

        public void Validate(UploadedFileData file, CultureInfo culture) {
            string fileName = ResolveDisplayFileName(file?.OriginalFileName);
            if (file == null || file.Content == null || file.Content.Length == 0) {
                string emptyMessage = m_localizer.GetText(LocalizationKeys.ERROR_FILE_EMPTY, culture, fileName);
                throw new InvalidFileUploadException(
                    fileName,
                    LocalizationKeys.ERROR_FILE_EMPTY,
                    emptyMessage,
                    fileName);
            }

            bool exceedsMaxSize = file.Content.Length > m_options.MaxFileSizeBytes;
            if (exceedsMaxSize) {
                string maxSizeMb = FormatMaxSizeMegabytes(m_options.MaxFileSizeBytes);
                string sizeMessage = m_localizer.GetText(
                    LocalizationKeys.ERROR_FILE_SIZE_EXCEEDED,
                    culture,
                    fileName,
                    maxSizeMb);
                throw new InvalidFileUploadException(
                    fileName,
                    LocalizationKeys.ERROR_FILE_SIZE_EXCEEDED,
                    sizeMessage,
                    fileName,
                    maxSizeMb);
            }

            string extension = Path.GetExtension(fileName).Trim().ToLowerInvariant();
            bool isExtensionAllowed = IsConfiguredExtension(extension)
                && s_allowedMimeByExtension.ContainsKey(extension);
            bool isContentTypeValid = isExtensionAllowed && IsValidContentType(extension, file.ContentType);
            bool hasValidMagicBytes = isContentTypeValid && MatchesMagicBytes(extension, file.Content);

            if (!hasValidMagicBytes) {
                string supportedTypes = FormatAllowedExtensions();
                string typeMessage = m_localizer.GetText(
                    LocalizationKeys.ERROR_FILE_TYPE_INVALID,
                    culture,
                    fileName,
                    supportedTypes);
                throw new InvalidFileUploadException(
                    fileName,
                    LocalizationKeys.ERROR_FILE_TYPE_INVALID,
                    typeMessage,
                    fileName,
                    supportedTypes);
            }
        }

        private bool IsConfiguredExtension(string extension) {
            bool hasExtension = !string.IsNullOrWhiteSpace(extension);
            if (!hasExtension) {
                return false;
            }

            return m_options.AllowedExtensions.Any(allowed =>
                string.Equals(allowed?.Trim(), extension, StringComparison.OrdinalIgnoreCase));
        }

        private string FormatAllowedExtensions() {
            IEnumerable<string> normalized = m_options.AllowedExtensions
                .Where(extension => !string.IsNullOrWhiteSpace(extension))
                .Select(extension => extension.Trim().ToLowerInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase);

            return string.Join(", ", normalized);
        }

        private static string ResolveDisplayFileName(string? originalFileName) {
            bool hasName = !string.IsNullOrWhiteSpace(originalFileName);
            return hasName ? originalFileName!.Trim() : UNKNOWN_FILE_NAME;
        }

        private static string FormatMaxSizeMegabytes(long maxBytes) {
            double megabytes = Math.Round(maxBytes / BYTES_PER_MEGABYTE, 2);
            return megabytes.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static bool IsValidContentType(string extension, string? contentType) {
            bool hasContentType = !string.IsNullOrWhiteSpace(contentType);
            if (!hasContentType) {
                return false;
            }

            string mediaType = contentType!.Split(';')[0].Trim();
            bool hasAllowedMimes = s_allowedMimeByExtension.TryGetValue(extension, out string[]? allowedMimes);
            if (!hasAllowedMimes || allowedMimes == null) {
                return false;
            }

            return allowedMimes.Any(allowed =>
                string.Equals(allowed, mediaType, StringComparison.OrdinalIgnoreCase));
        }

        private static bool MatchesMagicBytes(string extension, byte[] content) {
            switch (extension) {
                case ".jpg":
                case ".jpeg":
                    return StartsWithBytes(content, 0, s_jpegSignature);
                case ".png":
                    return StartsWithBytes(content, 0, s_pngSignature);
                case ".gif":
                    return StartsWithBytes(content, 0, s_gif87aSignature)
                        || StartsWithBytes(content, 0, s_gif89aSignature);
                case ".webp":
                    return content.Length >= 12
                        && StartsWithBytes(content, 0, s_webpRiffSignature)
                        && StartsWithBytes(content, 8, s_webpFourCcSignature);
                default:
                    return false;
            }
        }

        private static bool StartsWithBytes(byte[] content, int offset, byte[] signature) {
            bool hasEnoughBytes = content.Length >= offset + signature.Length;
            if (!hasEnoughBytes) {
                return false;
            }

            for (int index = 0; index < signature.Length; index++) {
                if (content[offset + index] != signature[index]) {
                    return false;
                }
            }

            return true;
        }

        #endregion Methods
    }
}
