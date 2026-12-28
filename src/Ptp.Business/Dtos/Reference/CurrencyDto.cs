namespace Ptp.Business.Dtos.Reference {
    public sealed class CurrencyDto : ReferenceItemDto {
        #region Properties

        public string Code {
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
