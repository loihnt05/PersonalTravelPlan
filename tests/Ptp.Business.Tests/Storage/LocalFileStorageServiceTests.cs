using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Ptp.Business.Options;
using Ptp.Business.Storage;

namespace Ptp.Business.Tests.Storage {
    [TestFixture]
    public sealed class LocalFileStorageServiceTests {
        #region Fields

        private string m_tempDirectory = string.Empty;
        private LocalFileStorageService m_storageService = null!;

        #endregion Fields

        #region Methods

        [SetUp]
        public void SetUp() {
            m_tempDirectory = Path.Combine(
                Path.GetTempPath(),
                "PtpStorageTests_" + Guid.NewGuid().ToString("N"));

            IOptions<FileUploadOptions> options = Microsoft.Extensions.Options.Options.Create(new FileUploadOptions {
                StoragePath = m_tempDirectory
            });
            m_storageService = new LocalFileStorageService(options, NullLogger<LocalFileStorageService>.Instance);
        }

        [TearDown]
        public void TearDown() {
            if (Directory.Exists(m_tempDirectory)) {
                Directory.Delete(m_tempDirectory, recursive: true);
            }
        }

        [Test]
        public async Task SaveOpenAndDelete_RoundTripsBytesAndRemovesFile() {
            byte[] payload = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

            string storedFileName = await m_storageService.SaveAsync("Vacation Photo.PNG", payload);

            Assert.That(storedFileName, Does.EndWith(".png"));
            Assert.That(storedFileName, Does.Not.Contain("Vacation"));

            using (Stream? stream = m_storageService.OpenRead(storedFileName)) {
                Assert.That(stream, Is.Not.Null);
                using (MemoryStream memoryStream = new MemoryStream()) {
                    await stream!.CopyToAsync(memoryStream);
                    Assert.That(memoryStream.ToArray(), Is.EqualTo(payload));
                }
            }

            m_storageService.DeleteIfExists(storedFileName);
            Assert.That(m_storageService.OpenRead(storedFileName), Is.Null);
        }

        [TestCase("../escape.png")]
        [TestCase("..\\escape.png")]
        [TestCase("nested/file.png")]
        [TestCase("")]
        public void OpenReadAndDelete_WhenPathTraversalOrInvalidName_SafelyIgnores(string unsafeName) {
            Assert.That(m_storageService.OpenRead(unsafeName), Is.Null);
            Assert.DoesNotThrow(() => m_storageService.DeleteIfExists(unsafeName));
        }

        #endregion Methods
    }
}
