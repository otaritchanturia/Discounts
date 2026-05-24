namespace Discounts.Application.Models.Auth.Register
{
    public class CustomerRegisterModel : UserRegisterRequestModel
    {
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Identifier { get; set; } = null!;

    }
}
