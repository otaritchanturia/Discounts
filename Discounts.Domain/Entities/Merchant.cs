using Discounts.Domain.Enums;
using Discounts.Domain.Interfaces;
using Discounts.Domain.User;

namespace Discounts.Domain.Entities
{
    public class Merchant : IUser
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
        public AppUser User { get; set; } = null!;
        public ICollection<Offer> Offers { get; set; } = new List<Offer>();
    }
}
