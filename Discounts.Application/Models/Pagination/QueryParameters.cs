namespace Discounts.Application.Models.Pagination
{
    public class QueryParameters
    {
        private const int MaxPageSize = 100;
        private const int DefaultPage = 1;
        private const int DefaultPageSize = 10;
        public string? Search { get; set; }

        private int _page = DefaultPage;
        public int Page
        {
            get => _page;
            set => _page = value < 1 ? DefaultPage : value;
        }

        private int _pageSize = DefaultPageSize;
        public int PageSize
        {
            get => _pageSize;
            set
            {
                if (value < 1)
                {
                    _pageSize = DefaultPageSize;
                }
                else
                {
                    _pageSize = value > MaxPageSize ? MaxPageSize : value;
                }
            }
        }
    }
}
