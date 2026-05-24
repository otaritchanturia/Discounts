namespace Discounts.Domain.Entities
{
    public class Reservation
    {
        public int Id { get; set; }
        public int OfferId { get; set; }
        public int CustomerId { get; set; }
        public DateTime ReservedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public int Quantity { get; set; }
        public decimal PurchaseTotal { get; set; }
        public bool IsCompleted { get; set; }

        public Offer Offer { get; set; } = null!;
        public Customer Customer { get; set; } = null!;
    }
}
