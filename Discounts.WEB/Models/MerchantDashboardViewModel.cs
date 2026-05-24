
namespace Discounts.WEB.Models
{
    public class MerchantDashboardViewModel
    {
        public string CompanyName { get; set; } = null!;
        public string LogoUrl { get; set; } = null!;
        public string Email { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public string Phone { get; set; } = null!;
        public decimal Balance { get; set; }
        public int ActiveOffers { get; set; }
        public int ExpiredOffers { get; set; }
        public int PendingOffers { get; set; }
        public decimal TotalSales { get; set; }
        public decimal ActiveOffersRevenue { get; set; }
        public decimal ExpiredOffersRevenue { get; set; }

    }
}
