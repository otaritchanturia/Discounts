namespace Discounts.Application.Models.Auth
{
    public class UserLoginRequestModel
    {
        public string Username { get; set; } = null!;
        public string Password { get; set; } = null!;
    }
}
