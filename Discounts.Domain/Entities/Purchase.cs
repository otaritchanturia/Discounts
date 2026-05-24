namespace Discounts.Domain.Entities
{
    public class Purchase
    {
        public int Id { get; set; }
        public int OfferId { get; set; }
        public int CustomerId { get; set; }
        public int Quantity { get; set; }
        public decimal PurchaseTotal { get; set; }
        public DateTime PurchaseDate { get; set; }
        public string CouponCode { get; set; } = null!;

        public Offer Offer { get; set; } = null!;
        public Customer Customer { get; set; } = null!;
    }
}
