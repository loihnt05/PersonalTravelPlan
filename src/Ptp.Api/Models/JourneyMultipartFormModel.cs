using System.Collections.Generic;
using Microsoft.AspNetCore.Http;

namespace Ptp.Api.Models {
    public sealed class JourneyMultipartFormModel {
        #region Properties

        public string Payload {
            get;
            set;
        } = string.Empty;

        public List<IFormFile> Images {
            get;
            set;
        } = new List<IFormFile>();

        #endregion Properties
    }
}
