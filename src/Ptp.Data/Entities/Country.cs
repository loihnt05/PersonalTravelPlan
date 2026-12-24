using System.Collections.Generic;

namespace Ptp.Data.Entities {
    public sealed class Country : BaseEntity {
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

        public string FlagCode {
            get;
            set;
        } = string.Empty;

        public ICollection<Place> Places {
            get;
            set;
        } = new List<Place>();

        public ICollection<Journey> Journeys {
            get;
            set;
        } = new List<Journey>();

        #endregion Properties
    }
}
