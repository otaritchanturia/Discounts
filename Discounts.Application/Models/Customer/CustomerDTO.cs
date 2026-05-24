using Discounts.Application.Models.Auth;
using Discounts.Domain.Enums;

namespace Discounts.Application.Models.Customer
{
    public class CustomerDTO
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

        public UserDTO User { get; set; } = null!;
    }
}
