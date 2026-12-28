using NUnit.Framework;
using Ptp.Business.Dtos.Common;
using Ptp.Business.Options;
using Ptp.Business.Pagination;

namespace Ptp.Business.Tests.Pagination {
    [TestFixture]
    public sealed class PaginationWindowTests {
        #region Fields

        private SearchOptions m_options = null!;

        #endregion Fields

        #region Methods

        [SetUp]
        public void SetUp() {
            m_options = new SearchOptions {
                DefaultPageSize = 5,
                MaxPageSize = 50,
                MaxSearchRows = 300
            };
        }

        [Test]
        public void Create_WhenPageOrPageSizeNonPositive_FallsBackToDefaults() {
            PaginationWindow window = PaginationWindow.Create(0, -10, 12, m_options);

            Assert.That(window.Page, Is.EqualTo(1));
            Assert.That(window.PageSize, Is.EqualTo(5));
            Assert.That(window.TotalCount, Is.EqualTo(12));
            Assert.That(window.EffectiveTotalCount, Is.EqualTo(12));
            Assert.That(window.TotalPages, Is.EqualTo(3));
            Assert.That(window.IsLimitReached, Is.False);
            Assert.That(window.SkipCount, Is.EqualTo(0));
            Assert.That(window.TakeCount, Is.EqualTo(5));
            Assert.That(window.HasItems, Is.True);
        }

        [Test]
        public void Create_WhenTotalCountExceedsMaxSearchRows_CapsEffectiveCountAndPartialLastPage() {
            PaginationWindow window = PaginationWindow.Create(6, 500, 350, m_options);

            Assert.That(window.Page, Is.EqualTo(6));
            Assert.That(window.PageSize, Is.EqualTo(50));
            Assert.That(window.TotalCount, Is.EqualTo(350));
            Assert.That(window.EffectiveTotalCount, Is.EqualTo(300));
            Assert.That(window.TotalPages, Is.EqualTo(6));
            Assert.That(window.IsLimitReached, Is.True);
            Assert.That(window.SkipCount, Is.EqualTo(250));
            Assert.That(window.TakeCount, Is.EqualTo(50));
            Assert.That(window.HasItems, Is.True);
        }

        [Test]
        public void Create_WhenPageOutOfRangeOrOverflowing_ReturnsEmptyWindow() {
            PaginationWindow overflowWindow = PaginationWindow.Create(int.MaxValue, 50, 20, m_options);
            PagedResultDto<string> emptyResult = overflowWindow.ToEmptyResult<string>();

            Assert.That(overflowWindow.HasItems, Is.False);
            Assert.That(overflowWindow.SkipCount, Is.EqualTo(0));
            Assert.That(overflowWindow.TakeCount, Is.EqualTo(0));
            Assert.That(emptyResult.Items, Is.Empty);
            Assert.That(emptyResult.Page, Is.EqualTo(int.MaxValue));
            Assert.That(emptyResult.TotalCount, Is.EqualTo(20));
            Assert.That(emptyResult.TotalPages, Is.EqualTo(1));
        }

        [Test]
        public void ToPagedResult_PopulatesAllMetadataFields() {
            PaginationWindow window = PaginationWindow.Create(2, 5, 12, m_options);
            PagedResultDto<int> result = window.ToPagedResult(new int[] { 6, 7, 8, 9, 10 });

            Assert.That(result.Items, Is.EqualTo(new int[] { 6, 7, 8, 9, 10 }));
            Assert.That(result.Page, Is.EqualTo(2));
            Assert.That(result.PageSize, Is.EqualTo(5));
            Assert.That(result.TotalCount, Is.EqualTo(12));
            Assert.That(result.EffectiveTotalCount, Is.EqualTo(12));
            Assert.That(result.TotalPages, Is.EqualTo(3));
            Assert.That(result.IsLimitReached, Is.False);
        }

        #endregion Methods
    }
}
