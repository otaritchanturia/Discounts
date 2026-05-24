using Discounts.Application.Models.Customer;
using Discounts.Application.Models.Offer;

namespace Discounts.Application.Models.Reservation
{
    public class ReservationDTO
    {
        public int Id { get; set; }
        public int OfferId { get; set; }
        public int CustomerId { get; set; }
        public DateTime ReservedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public int Quantity { get; set; }
        public decimal PurchaseTotal { get; set; }
        public bool IsCompleted { get; set; }
        public OfferDTO Offer { get; set; } = null!;
        public CustomerDTO Customer { get; set; } = null!;
    }
}
