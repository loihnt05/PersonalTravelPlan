namespace Ptp.Business.Options {
    public sealed class SearchOptions {
        #region Fields

        public const string SECTION_NAME = "Search";

        #endregion Fields

        #region Properties

        public int DefaultPageSize {
            get;
            set;
        } = 5;

        public int MaxPageSize {
            get;
            set;
        } = 100;

        public int MaxSearchRows {
            get;
            set;
        } = 300;

        #endregion Properties
    }
}
