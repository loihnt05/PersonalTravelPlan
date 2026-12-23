using System;
using NUnit.Framework;
using Ptp.Common.Helpers;

namespace Ptp.Business.Tests.Helpers {
    [TestFixture]
    public sealed class RowVersionHelperTests {
        #region Methods

        [Test]
        public void EncodeDecodeAndCompare_WorksCorrectly() {
            byte[] sample = new byte[] { 0, 0, 0, 0, 0, 0, 7, 209 };
            string encoded = RowVersionHelper.Encode(sample);

            Assert.That(encoded, Is.Not.Empty);
            bool decodedOk = RowVersionHelper.TryDecode(encoded, out byte[] decoded);
            Assert.That(decodedOk, Is.True);
            Assert.That(RowVersionHelper.AreEqual(sample, decoded), Is.True);
        }

        [Test]
        public void EncodeDecodeAndCompare_HandlesInvalidAndEmptyInputs() {
            Assert.That(RowVersionHelper.Encode(null), Is.EqualTo(string.Empty));
            Assert.That(RowVersionHelper.Encode(Array.Empty<byte>()), Is.EqualTo(string.Empty));

            Assert.That(RowVersionHelper.TryDecode(null, out byte[] _), Is.False);
            Assert.That(RowVersionHelper.TryDecode("   ", out byte[] _), Is.False);
            Assert.That(RowVersionHelper.TryDecode("not-base64!!!", out byte[] _), Is.False);
            Assert.That(RowVersionHelper.TryDecode(Convert.ToBase64String(new byte[] { 1, 2, 3 }), out byte[] _), Is.False);

            Assert.That(RowVersionHelper.AreEqual(null, new byte[8]), Is.False);
            Assert.That(RowVersionHelper.AreEqual(new byte[8], null), Is.False);
        }

        #endregion Methods
    }
}
