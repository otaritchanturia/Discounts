namespace Discounts.Application.Models.Offer
{
    public class OfferStatisticsDto
    {
        public int ActiveCount { get; set; }
        public int ExpiredCount { get; set; }
        public decimal ActiveRevenue { get; set; }
        public decimal ExpiredRevenue { get; set; }
    }
}
