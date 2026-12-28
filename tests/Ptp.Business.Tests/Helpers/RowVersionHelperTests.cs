using System;
using NUnit.Framework;
using Ptp.Common.Helpers;

namespace Ptp.Business.Tests.Helpers {
    [TestFixture]
    public sealed class RowVersionHelperTests {
        #region Methods

        [Test]
        public void EncodeAndDecode_WorksCorrectly() {
            byte[] sample = new byte[] { 0, 0, 0, 0, 0, 0, 7, 209 };
            string encoded = RowVersionHelper.Encode(sample);

            Assert.That(encoded, Is.Not.Empty);
            bool decodedOk = RowVersionHelper.TryDecode(encoded, out byte[] decoded);
            Assert.That(decodedOk, Is.True);
            Assert.That(decoded, Is.EqualTo(sample));
            Assert.That(RowVersionHelper.Decode(encoded), Is.EqualTo(sample));
        }

        [Test]
        public void EncodeAndDecode_HandlesInvalidAndEmptyInputs() {
            Assert.That(RowVersionHelper.Encode(null), Is.EqualTo(string.Empty));
            Assert.That(RowVersionHelper.Encode(Array.Empty<byte>()), Is.EqualTo(string.Empty));

            Assert.That(RowVersionHelper.TryDecode(null, out byte[] _), Is.False);
            Assert.That(RowVersionHelper.TryDecode("   ", out byte[] _), Is.False);
            Assert.That(RowVersionHelper.TryDecode("not-base64!!!", out byte[] _), Is.False);
            Assert.That(RowVersionHelper.TryDecode(Convert.ToBase64String(new byte[] { 1, 2, 3 }), out byte[] _), Is.False);

            Assert.Throws<FormatException>(() => RowVersionHelper.Decode(null));
            Assert.Throws<FormatException>(() => RowVersionHelper.Decode("not-base64!!!"));
            Assert.Throws<FormatException>(() => RowVersionHelper.Decode(Convert.ToBase64String(new byte[] { 1, 2, 3 })));
        }

        #endregion Methods
    }
}
