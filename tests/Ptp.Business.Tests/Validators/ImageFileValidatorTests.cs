using System.Collections.Generic;
using System.Globalization;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Ptp.Business.Dtos.Images;
using Ptp.Business.Options;
using Ptp.Business.Validators;
using Ptp.Common.Constants;
using Ptp.Common.Exceptions;
using Ptp.Common.Interfaces;
using Ptp.Common.Localization;

namespace Ptp.Business.Tests.Validators {
    [TestFixture]
    public sealed class ImageFileValidatorTests {
        #region Fields

        private static readonly byte[] s_validJpeg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
        private static readonly byte[] s_validPng = new byte[] {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00
        };
        private static readonly byte[] s_validGif89a = new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01 };
        private static readonly byte[] s_validWebp = new byte[] {
            0x52, 0x49, 0x46, 0x46, 0x12, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50
        };

        private IMessageLocalizer m_localizer = null!;
        private ImageFileValidator m_validator = null!;

        #endregion Fields

        #region Methods

        [SetUp]
        public void SetUp() {
            m_localizer = new ResourceMessageLocalizer();
            IOptions<FileUploadOptions> options = Microsoft.Extensions.Options.Options.Create(new FileUploadOptions {
                MaxFileSizeBytes = 1024,
                MaxFilesPerRequest = 2,
                AllowedExtensions = new string[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }
            });
            m_validator = new ImageFileValidator(options, m_localizer);
        }

        [Test]
        public void Validate_WhenSupportedImageTypesAndMagicBytesMatch_DoesNotThrow() {
            UploadedFileData jpeg = new UploadedFileData {
                OriginalFileName = "photo.JPG",
                ContentType = "image/jpeg",
                Content = s_validJpeg
            };
            UploadedFileData png = new UploadedFileData {
                OriginalFileName = "banner.png",
                ContentType = "image/png; charset=binary",
                Content = s_validPng
            };
            UploadedFileData gif = new UploadedFileData {
                OriginalFileName = "anim.gif",
                ContentType = "image/gif",
                Content = s_validGif89a
            };
            UploadedFileData webp = new UploadedFileData {
                OriginalFileName = "hero.webp",
                ContentType = "image/webp",
                Content = s_validWebp
            };

            Assert.DoesNotThrow(() => m_validator.Validate(jpeg, new CultureInfo("en")));
            Assert.DoesNotThrow(() => m_validator.Validate(png, new CultureInfo("en")));
            Assert.DoesNotThrow(() => m_validator.Validate(gif, new CultureInfo("en")));
            Assert.DoesNotThrow(() => m_validator.Validate(webp, new CultureInfo("fr")));
        }

        [Test]
        public void Validate_WhenFileIsEmpty_ThrowsLocalizedInvalidFileUploadException() {
            UploadedFileData emptyFile = new UploadedFileData {
                OriginalFileName = "empty.png",
                ContentType = "image/png",
                Content = System.Array.Empty<byte>()
            };

            InvalidFileUploadException? enEx = Assert.Throws<InvalidFileUploadException>(
                () => m_validator.Validate(emptyFile, new CultureInfo("en")));
            Assert.That(enEx, Is.Not.Null);
            Assert.That(enEx!.ErrorCode, Is.EqualTo(ErrorCodes.INVALID_FILE_UPLOAD));
            Assert.That(enEx.MessageKey, Is.EqualTo(LocalizationKeys.ERROR_FILE_EMPTY));
            Assert.That(enEx.Message, Does.Contain("empty.png"));

            InvalidFileUploadException? frEx = Assert.Throws<InvalidFileUploadException>(
                () => m_validator.Validate(emptyFile, new CultureInfo("fr")));
            Assert.That(frEx, Is.Not.Null);
            Assert.That(frEx!.Message, Does.Contain("vide"));
        }

        [Test]
        public void Validate_WhenFileSizeExceedsLimit_ThrowsLocalizedSizeExceededException() {
            byte[] oversizedPng = new byte[2048];
            System.Array.Copy(s_validPng, oversizedPng, s_validPng.Length);

            UploadedFileData file = new UploadedFileData {
                OriginalFileName = "huge.png",
                ContentType = "image/png",
                Content = oversizedPng
            };

            InvalidFileUploadException? ex = Assert.Throws<InvalidFileUploadException>(
                () => m_validator.Validate(file, new CultureInfo("en")));

            Assert.That(ex, Is.Not.Null);
            Assert.That(ex!.MessageKey, Is.EqualTo(LocalizationKeys.ERROR_FILE_SIZE_EXCEEDED));
            Assert.That(ex.FileName, Is.EqualTo("huge.png"));
        }

        [Test]
        public void Validate_WhenExtensionOrMimeOrMagicBytesInvalid_ThrowsFileTypeInvalidException() {
            UploadedFileData unsupportedExtension = new UploadedFileData {
                OriginalFileName = "script.svg",
                ContentType = "image/svg+xml",
                Content = new byte[] { 0x3C, 0x73, 0x76, 0x67 }
            };

            UploadedFileData spoofedExecutable = new UploadedFileData {
                OriginalFileName = "malware.jpg",
                ContentType = "image/jpeg",
                Content = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00 }
            };

            UploadedFileData mismatchedMime = new UploadedFileData {
                OriginalFileName = "photo.png",
                ContentType = "text/plain",
                Content = s_validPng
            };

            InvalidFileUploadException? extEx = Assert.Throws<InvalidFileUploadException>(
                () => m_validator.Validate(unsupportedExtension, new CultureInfo("en")));
            InvalidFileUploadException? spoofEx = Assert.Throws<InvalidFileUploadException>(
                () => m_validator.Validate(spoofedExecutable, new CultureInfo("en")));
            InvalidFileUploadException? mimeEx = Assert.Throws<InvalidFileUploadException>(
                () => m_validator.Validate(mismatchedMime, new CultureInfo("fr")));

            Assert.That(extEx!.MessageKey, Is.EqualTo(LocalizationKeys.ERROR_FILE_TYPE_INVALID));
            Assert.That(spoofEx!.MessageKey, Is.EqualTo(LocalizationKeys.ERROR_FILE_TYPE_INVALID));
            Assert.That(mimeEx!.MessageKey, Is.EqualTo(LocalizationKeys.ERROR_FILE_TYPE_INVALID));
            Assert.That(mimeEx.Message, Does.Contain(".png"));
        }

        [Test]
        public void ValidateBatch_WhenFileCountExceedsMaxFilesPerRequest_ThrowsTooManyFilesException() {
            List<UploadedFileData> files = new List<UploadedFileData> {
                new UploadedFileData { OriginalFileName = "a.png", ContentType = "image/png", Content = s_validPng },
                new UploadedFileData { OriginalFileName = "b.png", ContentType = "image/png", Content = s_validPng },
                new UploadedFileData { OriginalFileName = "c.png", ContentType = "image/png", Content = s_validPng }
            };

            InvalidFileUploadException? ex = Assert.Throws<InvalidFileUploadException>(
                () => m_validator.ValidateBatch(files, new CultureInfo("en")));

            Assert.That(ex, Is.Not.Null);
            Assert.That(ex!.MessageKey, Is.EqualTo(LocalizationKeys.ERROR_TOO_MANY_FILES));
            Assert.That(ex.Message, Does.Contain("2"));
        }

        #endregion Methods
    }
}
