namespace Ptp.Business.Options {
    public sealed class FileUploadOptions {
        #region Fields

        public const string SECTION_NAME = "FileUpload";

        #endregion Fields

        #region Properties

        public string StoragePath {
            get;
            set;
        } = "AppData/Uploads";

        public long MaxFileSizeBytes {
            get;
            set;
        } = 2097152;

        public int MaxFilesPerRequest {
            get;
            set;
        } = 10;

        public string[] AllowedExtensions {
            get;
            set;
        } = new string[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

        #endregion Properties
    }
}
