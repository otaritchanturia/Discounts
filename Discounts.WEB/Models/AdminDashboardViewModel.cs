using Discounts.Application.Models.Merchant;
using Discounts.Application.Models.Offer;
using Discounts.Application.Models.Pagination;

public class AdminDashboardViewModel
{
    public int TotalCustomers { get; set; }
    public int TotalMerchants { get; set; }
    public int PendingOffersCount { get; set; }
    public int TotalCategories { get; set; }

    public IEnumerable<OfferDTO> RecentOffers { get; set; }
    public IEnumerable<MerchantDTO> LatestMerchants { get; set; }
}
