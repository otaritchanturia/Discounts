using Discounts.Application.Models.Pagination;

namespace Discounts.Tests.PaginationTest
{
    public class QueryParametersTests
    {
        [Fact]
        public void Page_WhenLessThanOne_ShouldDefaultToOne()
        {
            var query = new QueryParameters
            {
                Page = -5
            };

            Assert.Equal(1, query.Page);
        }

        [Fact]
        public void Page_WhenValid_ShouldKeepValue()
        {
            var query = new QueryParameters
            {
                Page = 3
            };

            Assert.Equal(3, query.Page);
        }

        [Fact]
        public void PageSize_WhenLessThanOne_ShouldDefaultToTen()
        {
            var query = new QueryParameters
            {
                PageSize = 0
            };

            Assert.Equal(10, query.PageSize);
        }

        [Fact]
        public void PageSize_WhenGreaterThanMax_ShouldBeCappedAt100()
        {
            var query = new QueryParameters
            {
                PageSize = 999
            };

            Assert.Equal(100, query.PageSize);
        }

        [Fact]
        public void PageSize_WhenValid_ShouldKeepValue()
        {
            var query = new QueryParameters
            {
                PageSize = 25
            };

            Assert.Equal(25, query.PageSize);
        }
    }
}
