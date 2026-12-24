namespace Ptp.Business.Dtos.Reference {
    public sealed class CurrencyDto {
        #region Properties

        public long Id {
            get;
            set;
        }

        public string Code {
            get;
            set;
        } = string.Empty;

        public string Name {
            get;
            set;
        } = string.Empty;

        public string Symbol {
            get;
            set;
        } = string.Empty;

        #endregion Properties
    }
}
