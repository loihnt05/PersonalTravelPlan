using System;

namespace Ptp.Business.Dtos.Images {
    public sealed class UploadedFileData {
        #region Properties

        public string OriginalFileName {
            get;
            set;
        } = string.Empty;

        public string ContentType {
            get;
            set;
        } = string.Empty;

        public byte[] Content {
            get;
            set;
        } = Array.Empty<byte>();

        #endregion Properties
    }
}
