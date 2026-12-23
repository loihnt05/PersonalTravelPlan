using System.Collections.Generic;

namespace Ptp.Data.Entities {
    public sealed class Currency : BaseEntity {
        #region Properties

        public string Code {
            get;
            set;
        } = string.Empty;

        public string NameEn {
            get;
            set;
        } = string.Empty;

        public string NameFr {
            get;
            set;
        } = string.Empty;

        public string Symbol {
            get;
            set;
        } = string.Empty;

        public ICollection<Journey> Journeys {
            get;
            set;
        } = new List<Journey>();

        #endregion Properties
    }
}
