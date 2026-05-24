using Discounts.Application.Models.Customer;
using Discounts.Application.Models.Offer;

namespace Discounts.Application.Models.Purchase
{
    public class PurchaseDTO
    {
        public int Id { get; set; }
        public int OfferId { get; set; }
        public int? CustomerId { get; set; }
        public DateTime PurchaseDate { get; set; }
        public string CouponCode { get; set; } = null!;
        public int Quantity { get; set; }
        public decimal PurchaseTotal { get; set; }
        public OfferDTO Offer { get; set; } = null!;
        public CustomerDTO Customer { get; set; } = null!;
    }
}
