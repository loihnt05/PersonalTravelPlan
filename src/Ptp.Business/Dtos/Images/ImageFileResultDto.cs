using System.IO;

namespace Ptp.Business.Dtos.Images {
    public sealed class ImageFileResultDto {
        #region Properties

        public Stream Content {
            get;
            set;
        } = Stream.Null;

        public string ContentType {
            get;
            set;
        } = string.Empty;

        public string OriginalFileName {
            get;
            set;
        } = string.Empty;

        #endregion Properties
    }
}
