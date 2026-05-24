using Discounts.Domain.User;
using Discounts.Domain.Enums;
using Discounts.Domain.Interfaces;

namespace Discounts.Domain.Entities
{
    public class Customer : IUser
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public decimal Balance { get; set; } = 0;
        public string Identifier { get; set; } = null!;
        public string? ImageUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public AccountStatus Status { get; set; }
        public AppUser User { get; set; } = null!;
        public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
