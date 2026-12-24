using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ptp.Business.Interfaces;
using Ptp.Business.Options;

namespace Ptp.Business.Storage {
    public sealed class LocalFileStorageService : IFileStorageService {
        #region Fields

        private const int STREAM_BUFFER_SIZE = 81920;

        private readonly string m_rootDirectory;
        private readonly string m_rootDirectoryWithSeparator;
        private readonly ILogger<LocalFileStorageService> m_logger;

        #endregion Fields

        #region Constructors

        public LocalFileStorageService(
            IOptions<FileUploadOptions> options,
            ILogger<LocalFileStorageService> logger) {
            string configuredPath = options.Value.StoragePath;
            string resolvedPath = Path.IsPathRooted(configuredPath)
                ? Path.GetFullPath(configuredPath)
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configuredPath));

            m_rootDirectory = resolvedPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            m_rootDirectoryWithSeparator = m_rootDirectory + Path.DirectorySeparatorChar;
            m_logger = logger;
        }

        #endregion Constructors

        #region Methods

        public async Task<string> SaveAsync(
            string originalFileName,
            byte[] content,
            CancellationToken cancellationToken = default) {
            string extension = NormalizeExtension(originalFileName);
            string storedFileName = $"{Guid.NewGuid():N}{extension}";

            Directory.CreateDirectory(m_rootDirectory);
            string targetPath = ResolveSafePath(storedFileName);

            using (FileStream fileStream = new FileStream(
                targetPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                STREAM_BUFFER_SIZE,
                useAsync: true)) {
                await fileStream.WriteAsync(content, 0, content.Length, cancellationToken);
            }

            return storedFileName;
        }

        public Stream? OpenRead(string storedFileName) {
            bool hasFileName = !string.IsNullOrWhiteSpace(storedFileName);
            if (!hasFileName) {
                return null;
            }

            string? targetPath = TryResolveSafePath(storedFileName);
            if (targetPath == null) {
                return null;
            }

            bool exists = File.Exists(targetPath);
            if (!exists) {
                return null;
            }

            return new FileStream(
                targetPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                STREAM_BUFFER_SIZE,
                useAsync: true);
        }

        public void DeleteIfExists(string storedFileName) {
            bool hasFileName = !string.IsNullOrWhiteSpace(storedFileName);
            if (!hasFileName) {
                return;
            }

            string? targetPath = TryResolveSafePath(storedFileName);
            if (targetPath == null) {
                return;
            }

            try {
                bool exists = File.Exists(targetPath);
                if (exists) {
                    File.Delete(targetPath);
                }
            } catch (IOException ioException) {
                LogDeleteWarning(storedFileName, ioException);
            } catch (UnauthorizedAccessException unauthorizedException) {
                LogDeleteWarning(storedFileName, unauthorizedException);
            }
        }

        private string ResolveSafePath(string storedFileName) {
            string? resolved = TryResolveSafePath(storedFileName);
            if (resolved == null) {
                throw new InvalidOperationException($"Unsafe file path rejected for '{storedFileName}'.");
            }

            return resolved;
        }

        private string? TryResolveSafePath(string storedFileName) {
            string sanitizedName = Path.GetFileName(storedFileName);
            bool isSingleSegment = string.Equals(sanitizedName, storedFileName, StringComparison.Ordinal);
            if (!isSingleSegment || string.IsNullOrWhiteSpace(sanitizedName)) {
                return null;
            }

            string fullPath = Path.GetFullPath(Path.Combine(m_rootDirectory, sanitizedName));
            bool isInsideRoot = fullPath.StartsWith(m_rootDirectoryWithSeparator, StringComparison.OrdinalIgnoreCase);
            return isInsideRoot ? fullPath : null;
        }

        private static string NormalizeExtension(string originalFileName) {
            string rawExtension = Path.GetExtension(originalFileName ?? string.Empty);
            bool hasExtension = !string.IsNullOrWhiteSpace(rawExtension);
            if (!hasExtension) {
                return string.Empty;
            }

            return rawExtension.Trim().ToLowerInvariant();
        }

        private void LogDeleteWarning(string storedFileName, Exception exception) {
            bool isWarningEnabled = m_logger.IsEnabled(LogLevel.Warning);
            if (isWarningEnabled) {
                m_logger.LogWarning(
                    exception,
                    "Failed to delete stored image file {StoredFileName}.",
                    storedFileName);
            }
        }

        #endregion Methods
    }
}
