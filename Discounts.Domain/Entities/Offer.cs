using Discounts.Domain.Enums;

namespace Discounts.Domain.Entities
{
    public class Offer
    {
        public int Id { get; set; }
        public int MerchantId { get; set; }
        public string Title { get; set; } = null!;
        public string? Description { get; set; }
        public string ImageUrl { get; set; } = null!;
        public decimal OriginalPrice { get; set; }
        public decimal DiscountedPrice { get; set; }
        public int Quantity { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public OfferStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public Merchant Merchant { get; set; } = null!;
        public ICollection<Category> Categories { get; set; } = new List<Category>();
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
        public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();

    }
}
