using Discounts.Domain.Enums;
using Discounts.Domain.User;

namespace Discounts.Domain.Interfaces
{
    public interface IUser
    {
        int Id { get; set; }
        int UserId { get; set; }
        AccountStatus Status { get; set; }
        AppUser User { get; set; }
        DateTime CreatedAt { get; set; }

    }
}
