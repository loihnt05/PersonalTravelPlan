namespace Ptp.Business.Dtos.Reference {
    public sealed class CountryDto : ReferenceItemDto {
        #region Properties

        public string Code {
            get;
            set;
        } = string.Empty;

        public string FlagCode {
            get;
            set;
        } = string.Empty;

        #endregion Properties
    }
}
