using Discounts.Application.Models.Category;
using Discounts.Application.Models.Merchant;
using Discounts.Domain.Enums;

namespace Discounts.Application.Models.Offer
{
    public class OfferDTO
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
        public DateTime UpdatedAt { get; set; }
        public MerchantDTO Merchant { get; set; } = null!;
        public ICollection<CategoryDTO> Categories { get; set; } = new List<CategoryDTO>();
    }
}
