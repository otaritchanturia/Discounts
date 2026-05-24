using Discounts.Application.Models.Auth;
using Discounts.Domain.Enums;

namespace Discounts.Application.Models.Merchant
{
    public class MerchantDTO
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string CompanyName { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string LogoUrl { get; set; } = null!;
        public string Address { get; set; } = null!;
        public decimal Balance { get; set; }
        public DateTime CreatedAt { get; set; }
        public AccountStatus Status { get; set; }
        public UserDTO User { get; set; } = null!;

    }
}
