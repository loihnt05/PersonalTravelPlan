using System;
using Ptp.Common.Constants;

namespace Ptp.Common.Exceptions {
    [Serializable]
    public sealed class ImageNotFoundException : BusinessException {
        #region Constructors

        public ImageNotFoundException(long imageId)
            : base(
                ErrorCodes.IMAGE_NOT_FOUND,
                LocalizationKeys.ERROR_IMAGE_NOT_FOUND,
                $"Image with identifier {imageId} was not found.",
                imageId) {
            ImageId = imageId;
        }

        #endregion Constructors

        #region Properties

        public long ImageId {
            get;
        }

        #endregion Properties
    }
}
