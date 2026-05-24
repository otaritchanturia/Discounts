using Discounts.Application.Models.Auth;
using Discounts.Application.Models.Auth.Register;
using Discounts.Domain.User;

namespace Discounts.Application.Services.Abstractions
{
    public interface IUserService
    {
        Task<string> LoginAsync(UserLoginRequestModel model, CancellationToken cancellationToken);
        Task<int> RegisterAsync(UserRegisterRequestModel model, string roleName, CancellationToken cancellationToken);
        Task DeleteUserByIdAsync(int id, CancellationToken cancellationToken);
        Task<AppUser?> GetUserByIdAsync(int id, CancellationToken cancellationToken);
        Task BlockUserAsync(int id, CancellationToken cancellationToken, DateTime? blockUntil = null);
        Task UnblockUserAsync(int id, CancellationToken cancellationToken);
        Task<bool> ChangePasswordAsync(int id, string currentPassword, string newPassword, CancellationToken cancellationToken);
        Task<bool> CheckUserNameAsync(string userName, CancellationToken cancellationToken);
        Task<bool> ChangeEmailAsync(string email, int id, CancellationToken cancellationToken);
        Task<bool> ChangePhoneNumberAsync(string phoneNumber, int id, CancellationToken cancellationToken);
        Task AddClaimsAsync(int id, string claim, string value);
    }
}
