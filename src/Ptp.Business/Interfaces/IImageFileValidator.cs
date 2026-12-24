using System.Collections.Generic;
using System.Globalization;
using Ptp.Business.Dtos.Images;

namespace Ptp.Business.Interfaces {
    public interface IImageFileValidator {
        #region Methods

        void ValidateBatch(IReadOnlyList<UploadedFileData> files, CultureInfo culture);

        void Validate(UploadedFileData file, CultureInfo culture);

        #endregion Methods
    }
}
