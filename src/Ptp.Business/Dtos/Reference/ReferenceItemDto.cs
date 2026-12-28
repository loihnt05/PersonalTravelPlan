namespace Ptp.Business.Dtos.Reference {
    public abstract class ReferenceItemDto {
        #region Properties

        public long Id {
            get;
            set;
        }

        public string Name {
            get;
            set;
        } = string.Empty;

        #endregion Properties
    }
}
