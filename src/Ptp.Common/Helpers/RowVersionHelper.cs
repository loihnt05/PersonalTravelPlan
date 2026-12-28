using System;

namespace Ptp.Common.Helpers {
    public static class RowVersionHelper {
        #region Fields

        public const int ROW_VERSION_BYTE_LENGTH = 8;

        #endregion Fields

        #region Methods

        public static string Encode(byte[]? rowVersion) {
            bool isEmpty = rowVersion == null || rowVersion.Length == 0;
            if (isEmpty) {
                return string.Empty;
            }

            return Convert.ToBase64String(rowVersion!);
        }

        public static bool TryDecode(string? encodedRowVersion, out byte[] rowVersion) {
            rowVersion = Array.Empty<byte>();
            bool isBlank = string.IsNullOrWhiteSpace(encodedRowVersion);
            if (isBlank) {
                return false;
            }

            try {
                byte[] decoded = Convert.FromBase64String(encodedRowVersion!.Trim());
                bool isValidLength = decoded.Length == ROW_VERSION_BYTE_LENGTH;
                if (!isValidLength) {
                    return false;
                }

                rowVersion = decoded;
                return true;
            } catch (FormatException) {
                return false;
            }
        }

        public static byte[] Decode(string? encodedRowVersion) {
            bool isValid = TryDecode(encodedRowVersion, out byte[] rowVersion);
            if (!isValid) {
                throw new FormatException("Row version token is invalid.");
            }

            return rowVersion;
        }

        public static bool AreEqual(byte[]? left, byte[]? right) {
            if (left == null || right == null) {
                return false;
            }

            return left.AsSpan().SequenceEqual(right);
        }

        #endregion Methods
    }
}
