using Discounts.Application.Models.Pagination;

namespace Discounts.Tests.PaginationTest
{
    public class PaginatedResultTests
    {
        [Fact]
        public void TotalPages_ShouldCalculateCorrectly()
        {
            var result = new PaginatedResult<int>
            {
                TotalCount = 95,
                PageSize = 10
            };

            Assert.Equal(10, result.TotalPages);
        }

        [Fact]
        public void TotalPages_WhenExactDivision_ShouldReturnExactNumber()
        {
            var result = new PaginatedResult<int>
            {
                TotalCount = 100,
                PageSize = 10
            };

            Assert.Equal(10, result.TotalPages);
        }

        [Fact]
        public void TotalPages_WhenZeroTotalCount_ShouldReturnZero()
        {
            var result = new PaginatedResult<int>
            {
                TotalCount = 0,
                PageSize = 10
            };

            Assert.Equal(0, result.TotalPages);
        }
    }
}
